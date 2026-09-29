using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>FE-04 data access for <see cref="Room"/>.</summary>
public interface IRoomRepository : IGenericRepository<Room>
{
    /// <summary>Room totals (excluding inactive rooms) and occupied rooms per Mini-House.</summary>
    Task<IReadOnlyDictionary<Guid, RoomCount>> CountByMiniHouseAsync(IReadOnlyCollection<Guid> miniHouseIds, CancellationToken cancellationToken);
}

/// <summary>Read model returned by <see cref="IRoomRepository.CountByMiniHouseAsync"/>.</summary>
public sealed record RoomCount(Guid MiniHouseId, int Total, int Occupied);
