using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

public sealed class GetRoomByIdHandler(RoomAccessService access, IRoomRepository rooms, IMapper mapper)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the room does not exist.</exception>
    public async Task<RoomResponse> HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var room = await access.GetManagedRoomAsync(id, actorId, isAdmin, cancellationToken);
        var occupants = await rooms.ListCurrentOccupantsAsync(room.Id, cancellationToken);
        return mapper.Map<RoomResponse>(room) with
        {
            Occupants = occupants.Select(occupant => new RoomOccupantResponse(occupant.Id, occupant.FullName,
                occupant.CheckInDate, occupant.IsRepresentative)).ToList(),
        };
    }
}
