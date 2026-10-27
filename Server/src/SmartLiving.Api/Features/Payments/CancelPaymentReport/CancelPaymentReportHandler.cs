using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class CancelPaymentReportHandler(IPaymentRepository paymentRepository, PaymentAccessService access)
{
    /// <summary>
    /// A pending report never counted towards the due, so it is simply removed. Confirmed and rejected payments are
    /// part of the history and cannot be withdrawn.
    /// </summary>
    /// <exception cref="BusinessException">
    /// NOT_FOUND for another resident's payment or one the resident did not report, PAYMENT_NOT_PENDING once handled.
    /// </exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid paymentId, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        var row = await access.GetPaymentRowAsync(scope, paymentId, cancellationToken);
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
        if (payment is null || payment.RecordedBy != actor.UserId)
        {
            throw BusinessException.NotFound("payment");      // only the resident's own reports
        }
        if (payment.Status != PaymentStatus.Pending)
        {
            throw new BusinessException(ErrorKind.Conflict, "PAYMENT_NOT_PENDING",
                $"This payment is already {payment.Status.ToLowerInvariant()} and cannot be withdrawn.");
        }

        paymentRepository.Remove(payment);
        await access.SaveAsync(cancellationToken);

        var due = await access.GetDueRowAsync(scope, row.MonthlyDueId, cancellationToken);
        await access.NotifyOwnerAsync(due, "Cư dân đã hủy báo thanh toán",
            $"{due.ResidentName} (phòng {due.RoomCode}) đã hủy báo thanh toán {PaymentRules.Money(row.Amount)} cho kỳ {due.PeriodMonth}.",
            cancellationToken);
        return await access.BuildDetailAsync(scope, row.MonthlyDueId, cancellationToken);
    }
}
