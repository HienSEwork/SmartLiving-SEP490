using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class RecordPaymentHandler(
    IMonthlyDueRepository dueRepository,
    IPaymentRepository paymentRepository,
    PaymentAccessService access)
{
    /// <summary>
    /// UC-108: the managing owner records money received against a due. The owner is the confirming party, so the
    /// payment is confirmed at once and the due becomes PartiallyPaid, Overdue (still owed after the due date) or Paid.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for invalid input or an amount above the outstanding balance, NOT_FOUND outside the owner's
    /// Mini-Houses, DUE_ALREADY_PAID / DUE_CANCELLED when nothing can be paid.
    /// </exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid dueId, RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The request body is required.");
        }
        var amount = PaymentRules.Amount(request.Amount);
        var method = PaymentRules.Method(request.Method);
        var reference = PaymentRules.Reference(request.ReferenceCode, method);
        var paidAt = PaymentRules.PaidAt(request.PaidAt, access.Now);

        var scope = PaymentAccessService.ScopeOf(actor);
        await access.RefreshAsync(scope, cancellationToken);      // late fee and status up to date before paying
        var row = await access.GetDueRowAsync(scope, dueId, cancellationToken);
        var due = await dueRepository.GetByIdAsync(dueId, cancellationToken) ?? throw BusinessException.NotFound("monthly due");
        if (due.Status == MonthlyDueStatus.Cancelled || due.Outstanding() == 0)
        {
            throw PaymentRules.DueClosed(due);
        }
        if (amount > due.Outstanding())
        {
            throw PaymentRules.Invalid("amount", $"The amount cannot exceed the outstanding balance of {PaymentRules.Money(due.Outstanding())}.");
        }

        var now = access.Now;
        var payment = new Payment(Guid.NewGuid(), dueId, amount, method, reference, paidAt, actor.UserId, now);
        payment.Confirm(actor.UserId, now);
        await paymentRepository.AddAsync(payment, cancellationToken);
        due.ApplyPayment(amount, access.Today, now);
        await access.SettleInvoiceAsync(due, cancellationToken);
        await access.AuditAsync(actor, PaymentAuditAction.RecordPayment, nameof(Payment), payment.Id,
            $"Due {dueId}: {amount:0} VND by {method}.", cancellationToken);
        await access.SaveAsync(cancellationToken);

        var remaining = due.Outstanding();
        await access.NotifyResidentAsync(row, "Đã ghi nhận thanh toán",
            $"Chủ nhà đã ghi nhận {PaymentRules.Money(amount)} cho kỳ {row.PeriodMonth}, phòng {row.RoomCode}. "
            + (remaining == 0 ? "Khoản phải trả đã được thanh toán đủ." : $"Còn lại {PaymentRules.Money(remaining)}."),
            cancellationToken);
        return await access.BuildDetailAsync(scope, dueId, cancellationToken);
    }
}
