using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CancelOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    OccupancyHistoryService history,
    TimeProvider clock)
{
    public async Task HandleAsync(
        Guid occupancyId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(occupancyId, actorId, isAdmin, cancellationToken);

        if (occupancy.Status != OccupancyStatus.Assigned)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "CANNOT_CANCEL_OCCUPANCY",
                $"Chỉ có thể hủy đăng ký lưu trú ở trạng thái 'Assigned'. Trạng thái hiện tại: '{occupancy.Status}'.");
        }

        await access.EnsureNoOpenContractAsync(occupancy.ResidentId, cancellationToken);
        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        // BR-23: a roommate takes over when the cancelled stay was the room's representative.
        var successor = await access.ChooseSuccessorAsync(occupancy, null, cancellationToken);

        // The resident was added for this room only; without it they no longer rent here.
        var now = clock.GetUtcNow().UtcDateTime;
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);
        resident?.Deactivate(now);

        await history.RecordAsync(ResidentHistory.AssignmentCancelled, occupancy.ResidentId,
            OccupancyHistoryService.Place(room, house), actorId, cancellationToken);
        await history.TellAsync(resident, occupancy.Id, $"Đã huỷ xếp phòng {room.RoomCode}",
            $"Chủ trọ đã huỷ việc xếp bạn vào phòng {room.RoomCode} · {house.Name}.", cancellationToken);
        if (occupancy.IsRepresentative)
        {
            await history.RepresentativeChangedAsync(occupancy, successor, room, house, actorId, leaving: true, cancellationToken);
        }
        context.Set<Occupancy>().Remove(occupancy);
        await access.SaveDepartureAsync(successor, now, cancellationToken);
    }
}
