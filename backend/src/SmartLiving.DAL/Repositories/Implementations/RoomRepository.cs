using Microsoft.EntityFrameworkCore;
using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class RoomRepository(SmartLivingDbContext context)
    : GenericRepository<Room>(context), IRoomRepository
{
    public async Task<IReadOnlyDictionary<Guid, RoomCount>> CountByMiniHouseAsync(
        IReadOnlyCollection<Guid> miniHouseIds, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(r => miniHouseIds.Contains(r.MiniHouseId) && r.Status != RoomStatus.Inactive)
            .GroupBy(r => r.MiniHouseId)
            .Select(g => new RoomCount(g.Key, g.Count(), g.Count(r => r.Status == RoomStatus.Occupied)))
            .ToDictionaryAsync(c => c.MiniHouseId, cancellationToken);
}
