using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceChargeRepository(SmartLivingDbContext context) : IMaintenanceChargeRepository
{
    public async Task<IReadOnlyDictionary<Guid, decimal>> PendingTotalsAsync(IReadOnlyCollection<Guid> contractIds,
        CancellationToken cancellationToken)
    {
        if (contractIds.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }
        var rows = await (
                from a in context.Set<MaintenanceAssessment>().AsNoTracking()
                join r in context.Set<MaintenanceRequest>() on a.RequestId equals r.Id
                join c in context.Set<RentalContract>() on new { r.RoomId, r.ResidentId } equals new { c.RoomId, c.ResidentId }
                where a.ShareStatus == ResidentShareStatus.Pending && contractIds.Contains(c.Id)
                select new { AssessmentId = a.Id, ContractId = c.Id, a.ResidentShare })
            .ToListAsync(cancellationToken);
        // Summed in memory (SQLite cannot sum decimals); a charge matching two contracts (a renewal) counts once.
        return rows.GroupBy(x => x.AssessmentId)
            .Select(g => g.OrderBy(x => x.ContractId).First())
            .GroupBy(x => x.ContractId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.ResidentShare));
    }

    public async Task<decimal> PendingOfResidentAsync(Guid roomId, Guid residentId, CancellationToken cancellationToken)
    {
        var shares = await (
                from a in context.Set<MaintenanceAssessment>().AsNoTracking()
                join r in context.Set<MaintenanceRequest>() on a.RequestId equals r.Id
                where a.ShareStatus == ResidentShareStatus.Pending && r.RoomId == roomId && r.ResidentId == residentId
                select a.ResidentShare)
            .ToListAsync(cancellationToken);
        return shares.Sum();    // in memory: SQLite cannot sum decimals
    }

    public async Task<decimal> BillPendingAsync(Guid contractId, Guid monthlyDueId, DateTime now, CancellationToken cancellationToken)
    {
        var charges = await (
                from a in context.Set<MaintenanceAssessment>()
                join r in context.Set<MaintenanceRequest>() on a.RequestId equals r.Id
                join c in context.Set<RentalContract>() on new { r.RoomId, r.ResidentId } equals new { c.RoomId, c.ResidentId }
                where a.ShareStatus == ResidentShareStatus.Pending && c.Id == contractId
                select a)
            .ToListAsync(cancellationToken);
        var total = 0m;
        // Tracked entities keep their unsaved state: a charge billed on another due in this unit of work is skipped.
        foreach (var charge in charges.Where(a => a.IsSharePending))
        {
            charge.Bill(monthlyDueId, now);
            total += charge.ResidentShare;
        }
        return total;
    }

    public async Task ReleaseAsync(Guid monthlyDueId, CancellationToken cancellationToken)
    {
        foreach (var charge in await BilledOnAsync(monthlyDueId, cancellationToken))
        {
            charge.ReleaseBill();
        }
    }

    public async Task CollectAsync(Guid monthlyDueId, DateTime now, CancellationToken cancellationToken)
    {
        foreach (var charge in await BilledOnAsync(monthlyDueId, cancellationToken))
        {
            charge.CollectWithDue(now);
        }
    }

    private Task<List<MaintenanceAssessment>> BilledOnAsync(Guid monthlyDueId, CancellationToken cancellationToken) =>
        context.Set<MaintenanceAssessment>()
            .Where(a => a.MonthlyDueId == monthlyDueId && a.ShareStatus == ResidentShareStatus.Billed)
            .ToListAsync(cancellationToken);
}
