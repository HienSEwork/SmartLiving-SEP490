using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

public sealed class ListRoomHousesHandler(IRoomRepository roomRepository)
{
    public async Task<IReadOnlyList<RoomHouseResponse>> HandleAsync(Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var houses = await roomRepository.ListHousesAsync(actorId, isAdmin, cancellationToken);
        return houses.Select(h => new RoomHouseResponse(h.Id, h.Name)).ToList();
    }
}
