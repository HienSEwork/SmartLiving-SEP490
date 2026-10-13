using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

public sealed class DeleteRoomHandler(IRoomRepository roomRepository, RoomAccessService access, TimeProvider clock)
{
    public async Task HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var room = await access.GetManagedRoomAsync(id, actorId, isAdmin, cancellationToken);
        var usage = await roomRepository.GetUsageAsync(id, cancellationToken);
        if (usage.CurrentResidents > 0 || usage.HasActiveContract || room.Status == RoomStatus.Occupied)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_IN_USE", "Không thể xóa phòng còn cư dân hoặc hợp đồng đang hiệu lực.");
        }
        // Preserve foreign-key-linked history. Inactive rooms disappear from management lists.
        room.Deactivate(clock.GetUtcNow().UtcDateTime);
        await access.SaveAsync(cancellationToken);
    }
}
