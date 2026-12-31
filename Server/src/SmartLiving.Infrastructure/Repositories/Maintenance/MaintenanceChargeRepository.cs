using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>
/// A share is charged to the contract stored on the assessment (<see cref="MaintenanceAssessment.ContractId"/>, the room
/// head's when the cost was agreed). It is billed on a due of that contract or of a renewal held by the same resident in the
/// same room, so a later tenant of the room is never billed for it.
/// </summary>
public sealed class MaintenanceChargeRepository(SmartLivingDbContext context) : IMaintenanceChargeRepository
{
    private IQueryable<(MaintenanceAssessment Charge, Guid ContractId)> PendingFor(IReadOnlyCollection<Guid> contractIds, bool tracked) =>
        from a in tracked ? context.Set<MaintenanceAssessment>() : context.Set<MaintenanceAssessment>().AsNoTracking()
        join held in context.Set<RentalContract>() on a.ContractId equals held.Id
        join c in context.Set<RentalContract>() on new { held.RoomId, held.ResidentId } equals new { c.RoomId, c.ResidentId }
        where a.ShareStatus == ResidentShareStatus.Pending && contractIds.Contains(c.Id)
        select ValueTuple.Create(a, c.Id);

    public async Task<IReadOnlyDictionary<Guid, decimal>> PendingTotalsAsync(IReadOnlyCollection<Guid> contractIds,
        CancellationToken cancellationToken)
    {
        if (contractIds.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }
        var rows = await PendingFor(contractIds, tracked: false).ToListAsync(cancellationToken);
        // Summed in memory (SQLite cannot sum decimals); a charge matching two contracts (a renewal) counts once.
        return rows.GroupBy(x => x.Charge.Id)
            .Select(g => g.OrderBy(x => x.ContractId).First())
            .GroupBy(x => x.ContractId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Charge.ResidentShare));
    }

    public async Task<decimal> PendingOfResidentAsync(Guid roomId, Guid residentId, CancellationToken cancellationToken)
    {
        var shares = await (
                from a in context.Set<MaintenanceAssessment>().AsNoTracking()
                join r in context.Set<MaintenanceRequest>() on a.RequestId equals r.Id
                join c in context.Set<RentalContract>() on a.ContractId equals (Guid?)c.Id into charged
                from contract in charged.DefaultIfEmpty()
                where a.ShareStatus == ResidentShareStatus.Pending && r.RoomId == roomId
                    && (contract == null ? r.ResidentId : contract.ResidentId) == residentId
                select a.ResidentShare)
            .ToListAsync(cancellationToken);
        return shares.Sum();    // in memory: SQLite cannot sum decimals
    }

    public async Task<decimal> BillPendingAsync(Guid contractId, Guid monthlyDueId, DateTime now, CancellationToken cancellationToken)
    {
        var charges = await PendingFor([contractId], tracked: true).Select(x => x.Charge).ToListAsync(cancellationToken);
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
