using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-06 data access for <see cref="Occupancy"/>.</summary>
public interface IOccupancyRepository : IGenericRepository<Occupancy>
{
    Task<bool> HasActiveResidentAsync(Guid residentId, Guid? excludeOccupancyId, CancellationToken cancellationToken);
    Task<bool> HasActiveRepresentativeAsync(Guid roomId, Guid? excludeOccupancyId, CancellationToken cancellationToken);
    Task<int> CountActiveByRoomAsync(Guid roomId, Guid? excludeOccupancyId, CancellationToken cancellationToken);

    /// <summary>BR-12: someone lives in, or is assigned to and about to move into, a room of the Mini-House.</summary>
    Task<bool> HasCurrentForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Occupancy>> ListByRoomAsync(Guid roomId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Occupancy>> ListByResidentAsync(Guid residentId, CancellationToken cancellationToken);

    /// <summary>
    /// BR-23: the current stay (tracked) that takes over as representative when <paramref name="leavingOccupancyId"/>
    /// leaves the room: residents already living there before those still waiting to move in, then the longest stay.
    /// </summary>
    Task<Occupancy?> FindNextRepresentativeAsync(Guid roomId, Guid leavingOccupancyId, CancellationToken cancellationToken);
}
