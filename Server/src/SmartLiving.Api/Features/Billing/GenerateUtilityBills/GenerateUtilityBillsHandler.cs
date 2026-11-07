using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class GenerateUtilityBillsHandler(BillingService billing, IInvoiceRepository invoices)
{
    /// <summary>
    /// Generates the bill of every ready room of the period with the same rules as one room (UC-43); the other rooms are
    /// returned with the reason (bill already issued, reading or rate missing, nobody to bill). Empty rooms without any
    /// reading are left out. All bills are saved together.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid period; NOTHING_TO_BILL (with the reasons) when no room is ready.
    /// </exception>
    public async Task<GenerateBillsResponse> HandleAsync(Actor actor, GenerateUtilityBillsRequest request, CancellationToken cancellationToken)
    {
        var (period, start, end) = BillingRules.Period(request.PeriodMonth, billing.Today);
        var plans = (await billing.PlanAsync(actor.UserId, period, start, end, request.MiniHouseId, null, cancellationToken))
            .Where(p => !(p.Status == ChargeStatus.NoReadings && p.Room.RecipientOccupancyId is null))
            .ToList();
        var ready = plans.Where(p => p.Status == ChargeStatus.Ready).ToList();
        var skipped = plans.Where(p => p.Status != ChargeStatus.Ready)
            .Select(p => new SkippedBillResponse(p.Room.RoomId, p.Room.RoomCode, p.Room.MiniHouseName, p.Status, p.Reason ?? string.Empty))
            .ToList();
        if (ready.Count == 0)
        {
            var reasons = skipped.Count == 0
                ? "không có phòng nào có chỉ số điện nước."
                : string.Join(" ", skipped.Select(s => $"Phòng {s.RoomCode}: {s.Reason}"));
            throw BillingRules.Conflict("NOTHING_TO_BILL", $"Không tạo được hóa đơn nào cho kỳ {BillingRules.PeriodLabel(period)}: {reasons}", "periodMonth");
        }

        var issued = new List<(ChargePlan Plan, Invoice Invoice)>();
        foreach (var plan in ready)
        {
            issued.Add((plan, await billing.IssueAsync(plan, period, actor, cancellationToken)));
        }
        await billing.SaveAsync(cancellationToken);
        foreach (var (plan, invoice) in issued)
        {
            await billing.NotifyIssuedAsync(plan, invoice, cancellationToken);
        }

        var ids = issued.Select(i => i.Invoice.Id).ToHashSet();
        var rows = (await invoices.ListRowsAsync(BillingService.ScopeOf(actor), new InvoiceFilter(period, null, request.MiniHouseId, null), cancellationToken))
            .Where(r => ids.Contains(r.Id))
            .ToList();
        return new GenerateBillsResponse(period, await billing.ResponsesAsync(rows, cancellationToken), skipped);
    }
}
