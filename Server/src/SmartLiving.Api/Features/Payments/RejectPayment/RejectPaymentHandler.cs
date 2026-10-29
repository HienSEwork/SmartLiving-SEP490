using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class RejectPaymentHandler(IPaymentRepository paymentRepository, PaymentAccessService access)
{
    /// <summary>UC-109: the owner rejects a pending payment that was not received; the due is not changed.</summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid reason, NOT_FOUND outside the owner's Mini-Houses,
    /// PAYMENT_NOT_PENDING when already confirmed or rejected.
    /// </exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid paymentId, RejectPaymentRequest request, CancellationToken cancellationToken)
    {
        var reason = request?.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw PaymentRules.Required("reason", "reason");
        }
        if (reason.Length < PaymentRules.MinRejectReasonLength || reason.Length > PaymentRules.MaxRejectReasonLength
            || reason.Any(char.IsControl))
        {
            throw PaymentRules.Invalid("reason",
                $"The reason must be a single line of {PaymentRules.MinRejectReasonLength}-{PaymentRules.MaxRejectReasonLength} characters.");
        }

        var scope = PaymentAccessService.ScopeOf(actor);
        var row = await access.GetPaymentRowAsync(scope, paymentId, cancellationToken);
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken) ?? throw BusinessException.NotFound("payment");
        if (payment.Status != PaymentStatus.Pending)
        {
            throw new BusinessException(ErrorKind.Conflict, "PAYMENT_NOT_PENDING", $"This payment is already {payment.Status.ToLowerInvariant()}.");
        }

        payment.Reject(actor.UserId, reason, access.Now);
        await access.AuditAsync(actor, PaymentAuditAction.RejectPayment, nameof(Payment), payment.Id,
            $"Due {row.MonthlyDueId}: {payment.Amount:0} VND rejected: {reason}", cancellationToken);
        await access.SaveAsync(cancellationToken);

        var dueRow = await access.GetDueRowAsync(scope, row.MonthlyDueId, cancellationToken);
        await access.NotifyResidentAsync(dueRow, "Thanh toán bị từ chối",
            $"Khoản {PaymentRules.Money(payment.Amount)} cho kỳ {dueRow.PeriodMonth}, phòng {dueRow.RoomCode} không được xác nhận. Lý do: {reason}",
            cancellationToken);
        return await access.BuildDetailAsync(scope, row.MonthlyDueId, cancellationToken);
    }
}
