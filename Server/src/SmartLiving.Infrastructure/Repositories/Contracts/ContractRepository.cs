using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class ContractRepository(SmartLivingDbContext context)
    : GenericRepository<RentalContract>(context), IContractRepository
{
    // A renewed contract stays in force until its own end date; its successor starts the day after (UC-105).
    public Task<bool> HasOverlappingActiveAsync(Guid roomId, DateOnly startDate, DateOnly endDate, Guid? excludeId, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.RoomId == roomId && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
            && c.StartDate <= endDate && startDate <= c.EndDate
            && (!excludeId.HasValue || c.Id != excludeId.Value), cancellationToken);

    // Same last day as the monthly dues (MonthlyDueRepository.ListCandidatesAsync): an expired contract is charged to its
    // end date; a terminated one until it was ended or its holder left, and not at all when the holder never moved in.
    public async Task<EndedContract?> FindChargedInAsync(Guid roomId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        var ended = await Set.AsNoTracking()
            .Where(c => c.RoomId == roomId && (c.Status == ContractStatus.Expired || c.Status == ContractStatus.Terminated)
                && c.StartDate <= endDate && c.EndDate >= startDate)
            .Select(c => new { c.ContractNo, c.ResidentId, c.StartDate, c.EndDate, c.Status, c.TerminatedAt })
            .ToListAsync(cancellationToken);
        if (ended.Count == 0)
        {
            return null;
        }
        var stays = await Context.Set<Occupancy>().AsNoTracking()
            .Where(o => o.RoomId == roomId && o.Status != OccupancyStatus.Assigned)
            .Select(o => new { o.ResidentId, o.CheckInDate, o.CheckOutDate })
            .ToListAsync(cancellationToken);

        EndedContract? last = null;
        foreach (var c in ended)
        {
            var lastDay = c.EndDate;
            if (c.Status == ContractStatus.Terminated && c.TerminatedAt is { } at)
            {
                var day = VietnamTime.DateOf(at);
                if (day < lastDay) lastDay = day;
                var held = stays.FindAll(s => s.ResidentId == c.ResidentId && s.CheckInDate <= lastDay && (s.CheckOutDate is null || s.CheckOutDate >= c.StartDate));
                if (held.Count == 0) continue;
                if (held.TrueForAll(s => s.CheckOutDate is not null) && held.Max(s => s.CheckOutDate!.Value) is var left && left < lastDay) lastDay = left;
            }
            if (lastDay > startDate && (last is null || lastDay > last.LastDay)) last = new EndedContract(c.ContractNo, lastDay);
        }
        return last;
    }

    public Task<bool> HasActiveForRoomAsync(Guid roomId, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.RoomId == roomId && c.Status == ContractStatus.Active, cancellationToken);

    public Task<RentalContract?> FindCoveringAsync(Guid roomId, DateOnly day, CancellationToken cancellationToken) =>
        Set.AsNoTracking()
            .Where(c => c.RoomId == roomId && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
                && c.EndDate >= day
                // Taken over from another holder: until the new one starts paying, the days belong to the contract it replaced.
                && (c.StartDate <= day || Set.Any(old => old.Id == c.RenewedFromId && old.Status == ContractStatus.Terminated
                    && old.StartDate <= day && old.EndDate >= day)))
            .OrderByDescending(c => c.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasActiveForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.Status == ContractStatus.Active
            && Context.Set<Room>().Any(r => r.Id == c.RoomId && r.MiniHouseId == miniHouseId), cancellationToken);

    public async Task<int> MaxSequenceForYearAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"HD-{year}-";
        var numbers = await Set.AsNoTracking()
            .Where(c => c.ContractNo.StartsWith(prefix))
            .Select(c => c.ContractNo)
            .ToListAsync(cancellationToken);
        return numbers
            .Select(n => int.TryParse(n[prefix.Length..], out var seq) ? seq : 0)
            .DefaultIfEmpty(0)
            .Max();
    }
}
