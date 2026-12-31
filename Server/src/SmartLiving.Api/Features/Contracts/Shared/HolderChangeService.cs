using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>One contract of the new holder: the rest of <paramref name="Replaces"/>, on the same terms.</summary>
public sealed record ContractTakeover(RentalContract Replaces, DateOnly StartDate);

/// <summary>Someone of the room who can take the contract over.</summary>
public sealed record HolderCandidate(Guid ResidentId, string FullName, bool IsLiving, bool IsRepresentative);

/// <summary>What changing the holder of a contract does; shown to the owner first, then carried out.</summary>
public sealed record HolderChangePlan(
    ManagedContract Managed,
    IReadOnlyList<RentalContract> Ends,
    IReadOnlyList<ContractTakeover> Takeovers,
    DateOnly? HolderLeftOn,
    DateOnly? BilledUntil,
    IReadOnlyList<HolderCandidate> Candidates)
{
    public DateOnly StartDate => Takeovers[0].StartDate;
}

/// <summary>
/// FE-22: the person named on the contract leaves suddenly, or hands it over, while others go on renting the room. The
/// contract ends for the old holder and goes on for the new one with the same rent, deposit, payment day and end date.
/// Every day of the tenancy is charged once: the old holder pays until they left (or until today when they still live
/// there), and a month already billed to them is not billed again.
/// </summary>
public sealed class HolderChangeService(ContractService contracts, SmartLivingDbContext context)
{
    public async Task<HolderChangePlan> PlanAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var managed = await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        var contract = managed.Contract;
        if (contract.Status != ContractStatus.Active || contract.EndDate < contracts.Today)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_NOT_ACTIVE", "Chỉ đổi được người đứng tên của hợp đồng đang hiệu lực.");
        }
        managed.House.EnsureActive();

        // Renewed early: the contract it renewed is still in force and changes hands too.
        var previous = contract.RenewedFromId is { } previousId
            ? await context.Set<RentalContract>().FirstOrDefaultAsync(c => c.Id == previousId
                && c.Status == ContractStatus.Renewed && c.EndDate >= contracts.Today, cancellationToken)
            : null;
        IReadOnlyList<RentalContract> ends = previous is null ? [contract] : [previous, contract];

        var stays = await (
                from stay in context.Set<Occupancy>().AsNoTracking()
                join resident in context.Set<Resident>().AsNoTracking() on stay.ResidentId equals resident.Id
                where stay.RoomId == contract.RoomId
                select new { stay.ResidentId, resident.FullName, stay.Status, stay.IsRepresentative, stay.CheckInDate, stay.CheckOutDate })
            .ToListAsync(cancellationToken);
        var candidates = stays
            .Where(s => s.ResidentId != contract.ResidentId && (s.Status is OccupancyStatus.Active or OccupancyStatus.Assigned))
            .OrderByDescending(s => s.Status == OccupancyStatus.Active).ThenByDescending(s => s.IsRepresentative).ThenBy(s => s.CheckInDate)
            .Select(s => new HolderCandidate(s.ResidentId, s.FullName, s.Status == OccupancyStatus.Active, s.IsRepresentative))
            .ToList();

        var holder = stays.Where(s => s.ResidentId == contract.ResidentId).ToList();
        var livesHere = holder.Exists(s => s.Status == OccupancyStatus.Active);
        var leftOn = livesHere ? null : holder.Where(s => s.CheckOutDate >= ends[0].StartDate).Max(s => s.CheckOutDate);

        var endIds = ends.Select(c => c.Id).ToList();
        var lastPeriod = await context.Set<MonthlyDue>().AsNoTracking()
            .Where(d => endIds.Contains(d.ContractId) && d.Status != MonthlyDueStatus.Cancelled)
            .MaxAsync(d => (string?)d.PeriodMonth, cancellationToken);
        DateOnly? billedUntil = lastPeriod is null
            ? null
            : DateOnly.ParseExact($"{lastPeriod}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture).AddMonths(1).AddDays(-1);

        // A holder who signed but never came owes nothing: the others take over from the day the first of them moved in.
        var firstMoveIn = stays.Where(s => s.Status == OccupancyStatus.Active).Min(s => (DateOnly?)s.CheckInDate);
        var start = livesHere ? contracts.Today.AddDays(1) : leftOn?.AddDays(1) ?? firstMoveIn ?? contracts.Today;
        if (billedUntil >= start) start = billedUntil.Value.AddDays(1);
        if (start < ends[0].StartDate) start = ends[0].StartDate;

        // A renewed contract about to end is not worth a contract of its own: the renewal simply starts earlier.
        var takeovers = previous is not null && previous.EndDate > start
            ? [new ContractTakeover(previous, start), new ContractTakeover(contract, contract.StartDate)]
            : new List<ContractTakeover> { new(contract, previous is null && contract.StartDate > start ? contract.StartDate : start) };
        if (takeovers[^1].Replaces.EndDate <= takeovers[^1].StartDate)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_TERM_TOO_SHORT",
                $"Hợp đồng {contract.ContractNo} kết thúc ngày {contract.EndDate:dd/MM/yyyy}, không còn thời hạn để chuyển. Hãy chấm dứt và lập hợp đồng mới cho người đang ở.");
        }
        return new HolderChangePlan(managed, ends, takeovers, leftOn, billedUntil, candidates);
    }
}
