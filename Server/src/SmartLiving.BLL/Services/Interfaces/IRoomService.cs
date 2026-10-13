using SmartLiving.BLL.DTOs.Rooms;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-04 business logic (owner: VinhLT).</summary>
public interface IRoomService
{
    Task<IReadOnlyList<RoomHouseResponse>> ListHousesAsync(Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoomResponse>> ListAsync(Guid actorId, bool isAdmin, Guid? miniHouseId, CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the room does not exist.</exception>
    Task<RoomResponse> GetByIdAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<RoomResponse> CreateAsync(CreateRoomRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<RoomResponse> UpdateAsync(Guid id, UpdateRoomRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
}
