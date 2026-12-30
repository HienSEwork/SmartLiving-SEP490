using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class SetRepresentativeHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    OccupancyHistoryService history,
    TimeProvider clock)
{
    public async Task<OccupancyResponse> HandleAsync(
        Guid occupancyId,
        SetRepresentativeRequest request,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(occupancyId, actorId, isAdmin, cancellationToken);

        if (occupancy.Status is not (OccupancyStatus.Active or OccupancyStatus.Assigned))
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "OCCUPANCY_NOT_ACTIVE",
                $"Không thể chỉ định đại diện cho phòng khi trạng thái lưu trú là '{occupancy.Status}'. Chỉ áp dụng cho cư dân đang ở ('Active' hoặc 'Assigned').");
        }

        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;

        if (request.IsRepresentative == occupancy.IsRepresentative)
        {
            return occupancy.ToResponse(room, house, resident);
        }

        if (request.IsRepresentative)
        {
            // BR-23: while people live in the room, it is one of them.
            if (occupancy.Status != OccupancyStatus.Active && await context.Set<Occupancy>()
                    .AnyAsync(o => o.RoomId == room.Id && o.Status == OccupancyStatus.Active, cancellationToken))
            {
                throw OccupancyValidation.RepresentativeMustLiveThere(room.RoomCode, "isRepresentative");
            }

            // If setting representative to true, unset any other representative in this room
            var otherRepresentatives = await context.Set<Occupancy>()
                .Where(o => o.RoomId == room.Id
                            && o.Id != occupancy.Id
                            && o.IsRepresentative
                            && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active))
                .ToListAsync(cancellationToken);

            foreach (var rep in otherRepresentatives)
            {
                rep.SetRepresentative(false, now);
            }
            await history.RepresentativeChangedAsync(otherRepresentatives.FirstOrDefault(), occupancy, room, house, actorId, leaving: false, cancellationToken);

            await access.SaveInOrderAsync(() =>
            {
                occupancy.SetRepresentative(true, now);
                return Task.CompletedTask;
            }, cancellationToken);
        }
        else
        {
            // The role is handed over, never dropped: the next roommate takes it.
            var successor = await access.ChooseSuccessorAsync(occupancy, null, cancellationToken);
            if (successor is null || (occupancy.Status == OccupancyStatus.Active && successor.Status != OccupancyStatus.Active))
            {
                throw OccupancyValidation.RepresentativeRequired(room.RoomCode);
            }
            occupancy.SetRepresentative(false, now);
            await history.RepresentativeChangedAsync(occupancy, successor, room, house, actorId, leaving: false, cancellationToken);
            await access.SaveDepartureAsync(successor, now, cancellationToken);
        }

        return occupancy.ToResponse(room, house, resident);
    }
}
