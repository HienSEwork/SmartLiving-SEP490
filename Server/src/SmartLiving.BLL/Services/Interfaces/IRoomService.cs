using SmartLiving.BLL.DTOs.Rooms;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-04 business logic (owner: VinhLT).</summary>
public interface IRoomService
{
    Task<IReadOnlyList<RoomResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the room does not exist.</exception>
    Task<RoomResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
