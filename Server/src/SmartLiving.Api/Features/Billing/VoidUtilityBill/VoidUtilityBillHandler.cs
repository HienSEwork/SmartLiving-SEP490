using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class VoidUtilityBillHandler(
    IInvoiceRepository invoices,
    IInvoiceItemRepository items,
    BillingService billing)
{
    public const int MinReasonLength = 5;
    public const int MaxReasonLength = 300;

    /// <summary>
    /// Cancels an issued bill that no monthly due charges (a due must be removed first): the bill stays in the history as
    /// Void with the reason, its lines release their readings, which are unlocked (BR-27) so they can be corrected, and
    /// the room can be billed again for the period (BR-30). Audited; the residents are told.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid reason; NOT_FOUND outside the owner's scope; BILL_NOT_ISSUED for a paid or
    /// cancelled bill; BILL_IN_DUE when a monthly due charges it.
    /// </exception>
    public async Task<InvoiceResponse> HandleAsync(Actor actor, Guid id, VoidUtilityBillRequest? request, CancellationToken cancellationToken)
    {
        var reason = request?.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw BillingRules.Required("reason", "Vui lòng nhập lý do hủy hóa đơn.");
        }
        if (reason.Length < MinReasonLength || reason.Length > MaxReasonLength || reason.Any(char.IsControl))
        {
            throw BillingRules.Invalid("reason", $"Lý do phải từ {MinReasonLength} đến {MaxReasonLength} ký tự, viết trên một dòng.");
        }
        var scope = BillingService.ScopeOf(actor);
        var row = await invoices.GetRowAsync(scope, id, cancellationToken) ?? throw BusinessException.NotFound("invoice");
        var invoice = await invoices.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("invoice");
        if (invoice.Status != InvoiceStatus.Issued)
        {
            throw BillingRules.Conflict("BILL_NOT_ISSUED", invoice.Status == InvoiceStatus.Paid
                ? "Hóa đơn đã được thanh toán nên không thể hủy."
                : "Hóa đơn này đã được hủy trước đó.");
        }
        if (await invoices.ChargingDuePeriodAsync(id, cancellationToken) is { } period)
        {
            throw BillingRules.Conflict("BILL_IN_DUE",
                $"Hóa đơn đang nằm trong khoản thu kỳ {BillingRules.PeriodLabel(period)}. Hãy xóa khoản thu đó ở trang Thanh toán trước (khi chưa có thanh toán).");
        }

        var lines = await items.ListTrackedAsync(id, cancellationToken);
        await invoices.UnlockReadingsAsync(lines.Where(l => l.MeterReadingId is not null).Select(l => l.MeterReadingId!.Value).ToList(),
            cancellationToken);
        foreach (var item in lines)
        {
            item.ReleaseReading();
        }
        invoice.MarkVoid(reason, billing.Now);
        await billing.AuditAsync(actor, BillingAuditAction.VoidBill, nameof(Invoice), id, $"{row.RoomCode} {row.PeriodMonth}: {reason}", cancellationToken);
        await billing.SaveAsync(cancellationToken);
        await billing.NotifyVoidedAsync(row, reason, cancellationToken);

        var updated = await invoices.GetRowAsync(scope, id, cancellationToken) ?? throw BusinessException.NotFound("invoice");
        return (await billing.ResponsesAsync([updated], cancellationToken))[0];
    }
}
