using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class DeleteDueHandler(
    IMonthlyDueRepository dueRepository, IPaymentRepository paymentRepository, IMaintenanceChargeRepository charges,
    PaymentAccessService access)
{
    /// <summary>
    /// Removes a due created by mistake (wrong period, rent or bill) while no money is involved yet: no payment recorded,
    /// reported or rejected against it. Its utility bill is released, so generating the dues again charges it. The
    /// removal and its reason are audited (BR-44) and the resident is told.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid reason; NOT_FOUND for a due outside the owner's scope; DUE_HAS_PAYMENTS when
    /// a payment exists.
    /// </exception>
    public async Task HandleAsync(Actor actor, Guid id, DeleteDueRequest? request, CancellationToken cancellationToken)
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
        var row = await access.GetDueRowAsync(scope, id, cancellationToken);
        if (await paymentRepository.AnyAsync(p => p.MonthlyDueId == id, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "DUE_HAS_PAYMENTS",
                "Khoản thu đã có thanh toán hoặc báo thanh toán nên không xóa được. Hãy ghi nhận phần chênh lệch hoặc liên hệ cư dân.");
        }
        var due = await dueRepository.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("monthly due");
        await charges.ReleaseAsync(id, cancellationToken);
        dueRepository.Remove(due);
        await access.AuditAsync(actor, PaymentAuditAction.DeleteDue, nameof(Domain.Entities.MonthlyDue), id,
            string.Create(CultureInfo.InvariantCulture, $"{row.RoomCode} {row.PeriodMonth}: {row.TotalAmount:0} VND removed. Reason: {reason}"),
            cancellationToken);
        await access.SaveAsync(cancellationToken);
        await access.NotifyResidentAsync(row, $"Khoản thu kỳ {row.PeriodMonth} đã được hủy",
            $"Chủ nhà đã hủy khoản thu {PaymentRules.Money(row.TotalAmount)} của phòng {row.RoomCode} ({row.MiniHouseName}). Lý do: {reason}",
            cancellationToken);
    }
}
