using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-04 data access for <see cref="Room"/>.</summary>
public interface IRoomRepository : IGenericRepository<Room>
{
    Task<IReadOnlyList<RoomHouse>> ListHousesAsync(Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<IReadOnlyList<Room>> ListManagedAsync(Guid actorId, bool isAdmin, Guid? miniHouseId, CancellationToken cancellationToken);
    Task<bool> CanManageHouseAsync(Guid miniHouseId, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(Guid miniHouseId, string roomCode, Guid? excludingId, CancellationToken cancellationToken);
    /// <summary>BR-15: another room that is not Inactive already uses this electricity or water meter code.</summary>
    Task<bool> MeterCodeInUseAsync(bool water, string meterCode, Guid? excludingId, CancellationToken cancellationToken);
    Task<RoomUsage> GetUsageAsync(Guid roomId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoomOccupant>> ListCurrentOccupantsAsync(Guid roomId, CancellationToken cancellationToken);

    /// <summary>Room totals (excluding inactive rooms) and occupied rooms per Mini-House.</summary>
    Task<IReadOnlyDictionary<Guid, RoomCount>> CountByMiniHouseAsync(IReadOnlyCollection<Guid> miniHouseIds, CancellationToken cancellationToken);
}

/// <summary>Read model returned by <see cref="IRoomRepository.CountByMiniHouseAsync"/>.</summary>
public sealed record RoomCount(Guid MiniHouseId, int Total, int Occupied);

public sealed record RoomHouse(Guid Id, string Name);
public sealed record RoomUsage(int CurrentResidents, bool HasActiveContract);
public sealed record RoomOccupant(Guid Id, string FullName, DateOnly CheckInDate, bool IsRepresentative);
