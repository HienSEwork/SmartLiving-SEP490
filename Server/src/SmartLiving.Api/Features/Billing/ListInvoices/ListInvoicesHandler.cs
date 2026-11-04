using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class ListInvoicesHandler(IInvoiceRepository invoices, BillingService billing)
{
    private static readonly string[] Statuses = [InvoiceStatus.Issued, InvoiceStatus.Paid, InvoiceStatus.Void];

    /// <summary>Owners see the bills of their Mini-Houses, residents their own (BR-05); each bill with its lines.</summary>
    /// <exception cref="Domain.Exceptions.BusinessException">MSG03 for an invalid period or status filter.</exception>
    public async Task<IReadOnlyList<InvoiceResponse>> HandleAsync(Actor actor, string? periodMonth, Guid? roomId, Guid? miniHouseId,
        string? status, CancellationToken cancellationToken)
    {
        var period = BillingRules.OptionalPeriod(periodMonth, "periodMonth");
        string? state = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            state = Statuses.FirstOrDefault(s => string.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase))
                    ?? throw BillingRules.Invalid("status", "Trạng thái hóa đơn không hợp lệ.");
        }
        var rows = await invoices.ListRowsAsync(BillingService.ScopeOf(actor), new InvoiceFilter(period, roomId, miniHouseId, state), cancellationToken);
        return await billing.ResponsesAsync(rows, cancellationToken);
    }
}
