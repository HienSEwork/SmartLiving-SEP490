using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class TransferOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    OccupancyHistoryService history,
    IOccupancyRepository occupancyRepository,
    TimeProvider clock)
{
    public async Task<OccupancyResponse> HandleAsync(
        Guid occupancyId,
        TransferOccupancyRequest request,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var oldOccupancy = await access.GetManagedOccupancyAsync(occupancyId, actorId, isAdmin, cancellationToken);

        if (oldOccupancy.Status is not (OccupancyStatus.Active or OccupancyStatus.Assigned))
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "OCCUPANCY_NOT_TRANSFERABLE",
                $"Không thể chuyển phòng khi trạng thái lưu trú là '{oldOccupancy.Status}'.");
        }

        if (oldOccupancy.RoomId == request.NewRoomId)
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "SAME_ROOM_TRANSFER",
                "Phòng chuyển đến phải khác với phòng hiện tại của cư dân.");
        }

        var (oldRoom, oldHouse) = await access.AuthorizeRoomAsync(oldOccupancy.RoomId, actorId, isAdmin, cancellationToken);
        var (newRoom, newHouse) = await access.AuthorizeRoomAsync(request.NewRoomId, actorId, isAdmin, cancellationToken);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == oldOccupancy.ResidentId, cancellationToken)
            ?? throw BusinessException.NotFound("Resident");

        OccupancyValidation.EnsureOpenForArrival(newRoom, newHouse);
        await access.EnsureCapacityAsync(newRoom, null, cancellationToken);
        OccupancyValidation.ValidateNote(request.Note);

        // Someone living here moves straight into the new room; someone still waiting only gets a different room.
        var living = oldOccupancy.Status == OccupancyStatus.Active;
        var now = clock.GetUtcNow().UtcDateTime;
        var today = VietnamTime.DateOf(now);
        var date = request.TransferDate ?? (living ? today : oldOccupancy.CheckInDate);
        if (living)
        {
            OccupancyValidation.ValidateDates(oldOccupancy.CheckInDate, date);
            OccupancyValidation.EnsureNotInFuture(date, today, "transferDate",
                "Ngày chuyển phòng không được sau hôm nay. Hãy ghi nhận khi cư dân đã chuyển.");
            // BR-20: the destination needs a contract in force that day.
            await access.EnsureContractCoversAsync(newRoom, resident.Id, date, cancellationToken);
        }
        else
        {
            await access.EnsureNoOpenContractAsync(resident.Id, cancellationToken);
            await access.EnsureAfterLastStayAsync(resident.Id, date, cancellationToken);
        }

        var (represents, replaces) = await access.DecideRepresentativeAsync(newRoom, living, request.IsRepresentative, null, cancellationToken);
        var successor = await access.ChooseSuccessorAsync(oldOccupancy, request.NextRepresentativeOccupancyId, cancellationToken);
        var wasRepresentative = oldOccupancy.IsRepresentative;
        var note = OccupancyValidation.Clean(request.Note);

        string? newNote;
        if (living)
        {
            oldOccupancy.MarkTransferred(date, now);
            oldOccupancy.SetRepresentative(false, now);
            await access.FreeRoomIfEmptyAsync(oldRoom, oldOccupancy.Id, now, cancellationToken);
            newNote = OccupancyValidation.JoinNotes($"Chuyển từ phòng {oldRoom.RoomCode}", note);
        }
        else
        {
            // They never lived in the old room: no stay is kept for it, only the entry in the history.
            context.Set<Occupancy>().Remove(oldOccupancy);
            newNote = note ?? oldOccupancy.TempResidenceNote;
        }

        var newOccupancy = new Occupancy(
            Guid.NewGuid(),
            newRoom.Id,
            resident.Id,
            date,
            represents,
            newNote,
            living ? oldOccupancy.Id : null,
            living ? OccupancyStatus.Active : OccupancyStatus.Assigned,
            now);

        await history.RecordAsync(living ? ResidentHistory.Transferred : ResidentHistory.AssignmentChanged, resident.Id,
            OccupancyHistoryService.Place(oldRoom, oldHouse) + " → " + OccupancyHistoryService.Place(newRoom, newHouse, $"{date:dd/MM/yyyy}", note),
            actorId, cancellationToken);
        await history.TellAsync(resident, newOccupancy.Id, $"Bạn được chuyển sang phòng {newRoom.RoomCode}",
            $"Chủ trọ ghi nhận bạn chuyển từ phòng {oldRoom.RoomCode} sang phòng {newRoom.RoomCode} ngày {date:dd/MM/yyyy}.", cancellationToken);
        if (wasRepresentative)
        {
            await history.RepresentativeChangedAsync(oldOccupancy, successor, oldRoom, oldHouse, actorId, leaving: true, cancellationToken);
        }
        replaces?.SetRepresentative(false, now);

        // The old stay is saved closed before the new one is inserted (one current room per resident); BR-23: a
        // roommate left in the old room takes over as its representative.
        await access.SaveDepartureAsync(successor, now, cancellationToken, async () =>
        {
            await occupancyRepository.AddAsync(newOccupancy, cancellationToken);
            if (represents)
            {
                await history.RepresentativeChangedAsync(replaces, newOccupancy, newRoom, newHouse, actorId, leaving: false, cancellationToken);
            }
            if (living && newRoom.Status == RoomStatus.Vacant)
            {
                newRoom.SetStatus(RoomStatus.Occupied, now);
            }
        });
        return newOccupancy.ToResponse(newRoom, newHouse, resident);
    }
}
