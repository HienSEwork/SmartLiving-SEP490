using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class RoomRepository(SmartLivingDbContext context)
    : GenericRepository<Room>(context), IRoomRepository
{
    public async Task<IReadOnlyList<RoomHouse>> ListHousesAsync(Guid actorId, bool isAdmin, CancellationToken cancellationToken) =>
        await Context.MiniHouses.AsNoTracking()
            .Where(h => h.Status == ActiveStatus.Active && (isAdmin || h.OwnerId == actorId))
            .OrderBy(h => h.Name).Select(h => new RoomHouse(h.Id, h.Name)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Room>> ListManagedAsync(Guid actorId, bool isAdmin, Guid? miniHouseId, CancellationToken cancellationToken) =>
        await (from room in Set.AsNoTracking()
               join house in Context.MiniHouses on room.MiniHouseId equals house.Id
               where house.Status == ActiveStatus.Active && (isAdmin || house.OwnerId == actorId)
                   && room.Status != RoomStatus.Inactive && (!miniHouseId.HasValue || room.MiniHouseId == miniHouseId)
               orderby room.Floor, room.RoomCode
               select room).ToListAsync(cancellationToken);

    public Task<bool> CanManageHouseAsync(Guid miniHouseId, Guid actorId, bool isAdmin, CancellationToken cancellationToken) =>
        Context.MiniHouses.AnyAsync(h => h.Id == miniHouseId && h.Status == ActiveStatus.Active
            && (isAdmin || h.OwnerId == actorId), cancellationToken);

    // EF translates ToUpper to SQL UPPER; do not use a CLR StringComparison overload (not translatable).
    // The service supplies an invariant-uppercase code. This also handles legacy lowercase rows on SQLite.
#pragma warning disable CA1311, CA1304, CA1862
    public Task<bool> CodeExistsAsync(Guid miniHouseId, string roomCode, Guid? excludingId, CancellationToken cancellationToken) =>
        Set.AnyAsync(r => r.MiniHouseId == miniHouseId && r.RoomCode.ToUpper() == roomCode
            && (!excludingId.HasValue || r.Id != excludingId), cancellationToken);
#pragma warning restore CA1311, CA1304, CA1862

#pragma warning disable CA1311, CA1304, CA1862 // compared in SQL, where ToUpper becomes UPPER()
    public Task<bool> MeterCodeInUseAsync(bool water, string meterCode, Guid? excludingId, CancellationToken cancellationToken)
    {
        var code = meterCode.ToUpper();
        var rooms = Set.Where(r => r.Status != RoomStatus.Inactive && (!excludingId.HasValue || r.Id != excludingId));
        return water
            ? rooms.AnyAsync(r => r.WaterMeterCode != null && r.WaterMeterCode.ToUpper() == code, cancellationToken)
            : rooms.AnyAsync(r => r.ElectricMeterCode != null && r.ElectricMeterCode.ToUpper() == code, cancellationToken);
    }
#pragma warning restore CA1311, CA1304, CA1862

    public async Task<RoomUsage> GetUsageAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var residents = await Context.Occupancies.CountAsync(o => o.RoomId == roomId
            && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active), cancellationToken);
        var contract = await Context.Contracts.AnyAsync(c => c.RoomId == roomId && c.Status == ContractStatus.Active, cancellationToken);
        return new RoomUsage(residents, contract);
    }

    public async Task<IReadOnlyList<RoomOccupant>> ListCurrentOccupantsAsync(Guid roomId, CancellationToken cancellationToken) =>
        await (from occupancy in Context.Occupancies.AsNoTracking()
               join resident in Context.Residents on occupancy.ResidentId equals resident.Id
               where occupancy.RoomId == roomId && occupancy.Status == OccupancyStatus.Active
               orderby occupancy.IsRepresentative descending, resident.FullName, occupancy.Id
               select new RoomOccupant(occupancy.Id, resident.FullName, occupancy.CheckInDate, occupancy.IsRepresentative))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, RoomCount>> CountByMiniHouseAsync(
        IReadOnlyCollection<Guid> miniHouseIds, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(r => miniHouseIds.Contains(r.MiniHouseId) && r.Status != RoomStatus.Inactive)
            .GroupBy(r => r.MiniHouseId)
            .Select(g => new RoomCount(g.Key, g.Count(), g.Count(r => r.Status == RoomStatus.Occupied)))
            .ToDictionaryAsync(c => c.MiniHouseId, cancellationToken);
}
