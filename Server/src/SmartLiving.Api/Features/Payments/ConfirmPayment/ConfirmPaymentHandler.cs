using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class ConfirmPaymentHandler(
    IMonthlyDueRepository dueRepository,
    IPaymentRepository paymentRepository,
    PaymentAccessService access)
{
    /// <summary>UC-109: a pending payment (reported by the resident) becomes Confirmed and counts towards the due (BR-48).</summary>
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's Mini-Houses, PAYMENT_NOT_PENDING when already confirmed or rejected,
    /// PAYMENT_EXCEEDS_OUTSTANDING when the due no longer needs that much (reject it instead).
    /// </exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid paymentId, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        await access.RefreshAsync(scope, cancellationToken);
        var row = await access.GetPaymentRowAsync(scope, paymentId, cancellationToken);
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken) ?? throw BusinessException.NotFound("payment");
        if (payment.Status != PaymentStatus.Pending)
        {
            throw new BusinessException(ErrorKind.Conflict, "PAYMENT_NOT_PENDING", $"This payment is already {payment.Status.ToLowerInvariant()}.");
        }
        var due = await dueRepository.GetByIdAsync(row.MonthlyDueId, cancellationToken) ?? throw BusinessException.NotFound("monthly due");
        if (due.Status == MonthlyDueStatus.Cancelled || due.Outstanding() == 0)
        {
            throw PaymentRules.DueClosed(due);
        }
        if (payment.Amount > due.Outstanding())
        {
            throw new BusinessException(ErrorKind.Conflict, "PAYMENT_EXCEEDS_OUTSTANDING",
                $"The payment ({PaymentRules.Money(payment.Amount)}) is more than the outstanding balance "
                + $"({PaymentRules.Money(due.Outstanding())}). Reject it and record the correct amount.");
        }

        var now = access.Now;
        payment.Confirm(actor.UserId, now);
        due.ApplyPayment(payment.Amount, access.Today, now);
        await access.SettleInvoiceAsync(due, cancellationToken);
        await access.AuditAsync(actor, PaymentAuditAction.ConfirmPayment, nameof(Payment), payment.Id,
            $"Due {due.Id}: {payment.Amount:0} VND by {payment.Method}; due is now {due.Status}.", cancellationToken);
        await access.SaveAsync(cancellationToken);

        var dueRow = await access.GetDueRowAsync(scope, due.Id, cancellationToken);
        await access.NotifyResidentAsync(dueRow, "Thanh toán đã được xác nhận",
            $"Chủ nhà đã xác nhận khoản {PaymentRules.Money(payment.Amount)} cho kỳ {dueRow.PeriodMonth}, phòng {dueRow.RoomCode}. "
            + (due.Outstanding() == 0 ? "Khoản phải trả đã được thanh toán đủ." : $"Còn lại {PaymentRules.Money(due.Outstanding())}."),
            cancellationToken);
        return await access.BuildDetailAsync(scope, due.Id, cancellationToken);
    }
}
