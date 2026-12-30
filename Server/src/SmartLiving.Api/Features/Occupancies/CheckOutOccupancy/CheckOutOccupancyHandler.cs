using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CheckOutOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    OccupancyHistoryService history,
    TimeProvider clock)
{
    public async Task<OccupancyResponse> HandleAsync(
        Guid occupancyId,
        CheckOutOccupancyRequest request,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(occupancyId, actorId, isAdmin, cancellationToken);

        // Someone who never moved in has nothing to give back: their waiting room is cancelled instead.
        if (occupancy.Status == OccupancyStatus.Assigned)
        {
            throw new BusinessException(ErrorKind.Conflict, "OCCUPANCY_NOT_CHECKED_IN",
                "Cư dân chưa nhận phòng nên không thể trả phòng. Hãy huỷ xếp phòng.");
        }
        if (occupancy.Status != OccupancyStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "OCCUPANCY_ALREADY_FINISHED", "Lượt lưu trú này đã kết thúc trước đó.");
        }

        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var checkOutDate = request.CheckOutDate ?? VietnamTime.DateOf(now);

        OccupancyValidation.ValidateDates(occupancy.CheckInDate, checkOutDate);
        OccupancyValidation.EnsureNotInFuture(checkOutDate, VietnamTime.DateOf(now), "checkOutDate",
            "Ngày trả phòng không được sau hôm nay. Hãy ghi nhận khi cư dân đã rời phòng.");
        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            OccupancyValidation.ValidateNote(request.Note);
        }

        // BR-23: a roommate takes over as representative when the representative leaves.
        var wasRepresentative = occupancy.IsRepresentative;
        var successor = await access.ChooseSuccessorAsync(occupancy, request.NextRepresentativeOccupancyId, cancellationToken);
        occupancy.CheckOut(checkOutDate, now);
        var note = OccupancyValidation.Clean(request.Note);
        occupancy.UpdateDetails(occupancy.CheckInDate, checkOutDate, false,
            note is null ? occupancy.TempResidenceNote : OccupancyValidation.JoinNotes(occupancy.TempResidenceNote, $"Trả phòng: {note}"), now);

        // A resident only exists while renting, so leaving the room ends the resident record (history is kept).
        resident?.Deactivate(now);

        await access.FreeRoomIfEmptyAsync(room, occupancy.Id, now, cancellationToken);

        await history.RecordAsync(ResidentHistory.CheckedOut, occupancy.ResidentId,
            OccupancyHistoryService.Place(room, house, $"{checkOutDate:dd/MM/yyyy}", note), actorId, cancellationToken);
        await history.TellAsync(resident, occupancy.Id, $"Bạn đã trả phòng {room.RoomCode}",
            $"Chủ trọ ghi nhận bạn trả phòng {room.RoomCode} ngày {checkOutDate:dd/MM/yyyy}. "
            + "Tài khoản của bạn vẫn dùng được để xem hoá đơn cũ và thanh toán khoản còn nợ.", cancellationToken);
        if (wasRepresentative)
        {
            await history.RepresentativeChangedAsync(occupancy, successor, room, house, actorId, leaving: true, cancellationToken);
        }
        await access.SaveDepartureAsync(successor, now, cancellationToken);
        return occupancy.ToResponse(room, house, resident);
    }
}
