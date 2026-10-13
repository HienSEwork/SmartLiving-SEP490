using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

public sealed class ListRoomsHandler(IRoomRepository roomRepository, RoomAccessService access, IMapper mapper)
{
    public async Task<IReadOnlyList<RoomResponse>> HandleAsync(Guid actorId, bool isAdmin, Guid? miniHouseId, CancellationToken cancellationToken)
    {
        if (miniHouseId.HasValue)
        {
            await access.AuthorizeHouseAsync(miniHouseId.Value, actorId, isAdmin, cancellationToken);
        }
        return mapper.Map<List<RoomResponse>>(await roomRepository.ListManagedAsync(actorId, isAdmin, miniHouseId, cancellationToken));
    }
}
