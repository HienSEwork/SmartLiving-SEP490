using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class OccupancyRepository(SmartLivingDbContext context)
    : GenericRepository<Occupancy>(context), IOccupancyRepository
{
    public async Task<bool> HasActiveResidentAsync(Guid residentId, Guid? excludeOccupancyId, CancellationToken cancellationToken) =>
        await Set.AnyAsync(o => o.ResidentId == residentId
            && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active)
            && (!excludeOccupancyId.HasValue || o.Id != excludeOccupancyId.Value), cancellationToken);

    public async Task<bool> HasActiveRepresentativeAsync(Guid roomId, Guid? excludeOccupancyId, CancellationToken cancellationToken) =>
        await Set.AnyAsync(o => o.RoomId == roomId
            && o.IsRepresentative
            && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active)
            && (!excludeOccupancyId.HasValue || o.Id != excludeOccupancyId.Value), cancellationToken);

    public async Task<int> CountActiveByRoomAsync(Guid roomId, Guid? excludeOccupancyId, CancellationToken cancellationToken) =>
        await Set.CountAsync(o => o.RoomId == roomId
            && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active)
            && (!excludeOccupancyId.HasValue || o.Id != excludeOccupancyId.Value), cancellationToken);

    public Task<bool> HasCurrentForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        Set.AnyAsync(o => (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active)
            && Context.Set<Room>().Any(r => r.Id == o.RoomId && r.MiniHouseId == miniHouseId), cancellationToken);

    public async Task<IReadOnlyList<Occupancy>> ListByRoomAsync(Guid roomId, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(o => o.RoomId == roomId)
            .OrderByDescending(o => o.CheckInDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Occupancy>> ListByResidentAsync(Guid residentId, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(o => o.ResidentId == residentId)
            .OrderByDescending(o => o.CheckInDate)
            .ToListAsync(cancellationToken);

    public async Task<Occupancy?> FindNextRepresentativeAsync(Guid roomId, Guid leavingOccupancyId, CancellationToken cancellationToken) =>
        await Set
            .Where(o => o.RoomId == roomId && o.Id != leavingOccupancyId
                && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active))
            .OrderBy(o => o.Status == OccupancyStatus.Active ? 0 : 1)
            .ThenBy(o => o.CheckInDate)
            .ThenBy(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
