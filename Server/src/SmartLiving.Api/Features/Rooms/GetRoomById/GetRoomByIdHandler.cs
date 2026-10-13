using AutoMapper;

namespace SmartLiving.Api.Features.Rooms;

public sealed class GetRoomByIdHandler(RoomAccessService access, IMapper mapper)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the room does not exist.</exception>
    public async Task<RoomResponse> HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken) =>
        mapper.Map<RoomResponse>(await access.GetManagedRoomAsync(id, actorId, isAdmin, cancellationToken));
}
