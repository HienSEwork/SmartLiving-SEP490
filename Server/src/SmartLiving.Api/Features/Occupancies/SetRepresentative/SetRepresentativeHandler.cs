using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class SetRepresentativeHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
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

        if (request.IsRepresentative)
        {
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

            await access.SaveInOrderAsync(() =>
            {
                occupancy.SetRepresentative(true, now);
                return Task.CompletedTask;
            }, cancellationToken);
        }
        else
        {
            occupancy.SetRepresentative(false, now);
            await access.SaveAsync(cancellationToken);
        }

        return occupancy.ToResponse(room, house, resident);
    }
}
