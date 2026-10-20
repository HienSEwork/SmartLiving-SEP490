using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CheckInOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    TimeProvider clock)
{
    public async Task<OccupancyResponse> HandleAsync(
        Guid occupancyId,
        CheckInOccupancyRequest request,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(occupancyId, actorId, isAdmin, cancellationToken);

        if (occupancy.Status != OccupancyStatus.Assigned)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "OCCUPANCY_NOT_ASSIGNED",
                $"Không thể nhận phòng khi trạng thái lưu trú là '{occupancy.Status}'. Chỉ có thể nhận phòng khi ở trạng thái 'Assigned'.");
        }

        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var checkInDate = request.CheckInDate ?? DateOnly.FromDateTime(now);

        OccupancyValidation.ValidateDates(checkInDate, occupancy.CheckOutDate);
        if (!string.IsNullOrWhiteSpace(request.TempResidenceNote))
        {
            OccupancyValidation.ValidateNote(request.TempResidenceNote);
        }

        occupancy.CheckIn(checkInDate, now);
        if (!string.IsNullOrWhiteSpace(request.TempResidenceNote))
        {
            occupancy.UpdateDetails(checkInDate, occupancy.CheckOutDate, occupancy.IsRepresentative,
                OccupancyValidation.Clean(request.TempResidenceNote), now);
        }

        if (room.Status == RoomStatus.Vacant)
        {
            room.SetStatus(RoomStatus.Occupied, now);
        }

        await access.SaveAsync(cancellationToken);
        return occupancy.ToResponse(room, house, resident);
    }
}
