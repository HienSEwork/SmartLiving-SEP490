using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CheckInOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    OccupancyHistoryService history,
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
        OccupancyValidation.EnsureOpenForArrival(room, house);

        var now = clock.GetUtcNow().UtcDateTime;
        var checkInDate = request.CheckInDate ?? VietnamTime.DateOf(now);

        // BR-20: check-in needs an Active rental contract of the room in force on the check-in day (FE-22); roommates
        // live under that contract. A contract that starts later does not let anyone move in early.
        await access.EnsureContractCoversAsync(room, occupancy.ResidentId, checkInDate, cancellationToken);

        OccupancyValidation.EnsureNotInFuture(checkInDate, VietnamTime.DateOf(now), "checkInDate",
            "Ngày nhận phòng không được sau hôm nay. Hãy ghi nhận khi cư dân đã đến ở.");
        await access.EnsureAfterLastStayAsync(occupancy.ResidentId, checkInDate, cancellationToken);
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

        await history.RecordAsync(ResidentHistory.CheckedIn, occupancy.ResidentId,
            OccupancyHistoryService.Place(room, house, $"{checkInDate:dd/MM/yyyy}"), actorId, cancellationToken);

        // BR-23: whoever lives in the room represents it; a representative who has not arrived yet gives way.
        var (represents, replaces) = await access.DecideRepresentativeAsync(room, movesInNow: true, requested: false, occupancy.Id, cancellationToken);
        if (represents && !occupancy.IsRepresentative)
        {
            replaces?.SetRepresentative(false, now);
            await history.RepresentativeChangedAsync(replaces, occupancy, room, house, actorId, leaving: false, cancellationToken);
            await access.SaveDepartureAsync(occupancy, now, cancellationToken);
        }
        else
        {
            await access.SaveAsync(cancellationToken);
        }
        return occupancy.ToResponse(room, house, resident);
    }
}
