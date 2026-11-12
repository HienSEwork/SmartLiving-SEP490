using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class AiAnomalyAlertRepository(SmartLivingDbContext context)
    : GenericRepository<AiAnomalyAlert>(context), IAiAnomalyAlertRepository
{
    public async Task<IReadOnlyList<AnomalyCandidate>> ListCandidatesAsync(DateTime since, CancellationToken cancellationToken) =>
        await (from m in Context.Set<MeterReading>().AsNoTracking()
               join r in Context.Set<Room>().AsNoTracking() on m.RoomId equals r.Id
               join h in Context.Set<MiniHouse>().AsNoTracking() on r.MiniHouseId equals h.Id
               where m.ReadingKind == ReadingKind.Periodic && m.RecordedAt >= since
                     && !Set.Any(a => a.MeterReadingId == m.Id)
               orderby m.RecordedAt
               select new AnomalyCandidate(m.Id, r.Id, r.RoomCode, h.OwnerId, h.Name, m.UtilityType, m.PeriodMonth,
                   m.CurrentIndex - m.PreviousIndex))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<decimal>> ListHistoryAsync(Guid roomId, string utilityType, string beforePeriod, int take,
        CancellationToken cancellationToken) =>
        await Context.Set<MeterReading>().AsNoTracking()
            .Where(m => m.RoomId == roomId && m.UtilityType == utilityType && m.ReadingKind == ReadingKind.Periodic
                        && m.PeriodMonth.CompareTo(beforePeriod) < 0)
            .OrderByDescending(m => m.PeriodMonth)
            .Select(m => m.CurrentIndex - m.PreviousIndex)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListResidentUserIdsAsync(Guid roomId, DateOnly movedInBefore, CancellationToken cancellationToken) =>
        await (from o in Context.Set<Occupancy>().AsNoTracking()
               join r in Context.Set<Resident>().AsNoTracking() on o.ResidentId equals r.Id
               where o.RoomId == roomId && o.Status == OccupancyStatus.Active && r.UserId != null && o.CheckInDate < movedInBefore
               select r.UserId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OccupiedRoom>> ListOccupiedRoomsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var stays = await (from o in Context.Set<Occupancy>().AsNoTracking()
                           join r in Context.Set<Resident>().AsNoTracking() on o.ResidentId equals r.Id
                           where r.UserId == userId && o.Status == OccupancyStatus.Active
                           select new { o.RoomId, o.CheckInDate })
            .ToListAsync(cancellationToken);
        return stays.GroupBy(s => s.RoomId)
            .Select(g => new OccupiedRoom(g.Key, g.Min(s => s.CheckInDate).ToString("yyyy-MM", CultureInfo.InvariantCulture)))
            .ToList();
    }

    public async Task<IReadOnlyList<AnomalyAlertRow>> ListRowsAsync(Guid? ownerId, IReadOnlyCollection<Guid>? roomIds,
        CancellationToken cancellationToken) =>
        await (from a in Set.AsNoTracking()
               join m in Context.Set<MeterReading>().AsNoTracking() on a.MeterReadingId equals m.Id
               join r in Context.Set<Room>().AsNoTracking() on a.RoomId equals r.Id
               join h in Context.Set<MiniHouse>().AsNoTracking() on r.MiniHouseId equals h.Id
               where (ownerId == null || h.OwnerId == ownerId) && (roomIds == null || roomIds.Contains(a.RoomId))
               orderby a.CreatedAt descending
               select new AnomalyAlertRow(a.Id, a.RoomId, r.RoomCode, h.Name, a.UtilityType, m.PeriodMonth,
                   a.BaselineValue, a.CurrentValue, a.DeviationPercent, a.Severity, a.Status, a.CreatedAt))
            .ToListAsync(cancellationToken);
}
