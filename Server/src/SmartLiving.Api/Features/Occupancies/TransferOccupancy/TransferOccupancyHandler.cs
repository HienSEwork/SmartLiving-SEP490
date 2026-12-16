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
    IOccupancyRepository occupancyRepository,
    IContractRepository contracts,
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

        var (oldRoom, _) = await access.AuthorizeRoomAsync(oldOccupancy.RoomId, actorId, isAdmin, cancellationToken);
        var (newRoom, newHouse) = await access.AuthorizeRoomAsync(request.NewRoomId, actorId, isAdmin, cancellationToken);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == oldOccupancy.ResidentId, cancellationToken)
            ?? throw BusinessException.NotFound("Resident");

        OccupancyValidation.EnsureOpenForArrival(newRoom, newHouse);
        await access.EnsureCapacityAsync(newRoom, null, cancellationToken);
        await access.EnsureSingleRepresentativeAsync(newRoom.Id, newRoom.RoomCode, request.IsRepresentative, null, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var transferDate = request.TransferDate ?? VietnamTime.DateOf(now);
        OccupancyValidation.ValidateDates(oldOccupancy.CheckInDate, transferDate);
        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            OccupancyValidation.ValidateNote(request.Note);
        }

        // The new stay keeps the old one's phase: read it before the old stay is closed.
        var targetStatus = oldOccupancy.Status == OccupancyStatus.Active ? OccupancyStatus.Active : OccupancyStatus.Assigned;

        // BR-20: someone living here moves straight in, so the destination needs a contract in force that day.
        if (targetStatus == OccupancyStatus.Active
            && !await contracts.HasActiveCoveringAsync(newRoom.Id, transferDate, cancellationToken))
        {
            throw OccupancyValidation.ContractNotInForce(newRoom.RoomCode, transferDate);
        }

        // 1. Mark old occupancy as Transferred
        var wasRepresentative = oldOccupancy.IsRepresentative;
        oldOccupancy.MarkTransferred(transferDate, now);
        oldOccupancy.SetRepresentative(false, now);

        // 2. Update old room status if no active occupants remain
        var remainingActiveCount = await occupancyRepository.CountActiveByRoomAsync(oldRoom.Id, oldOccupancy.Id, cancellationToken);
        if (remainingActiveCount == 0 && oldRoom.Status == RoomStatus.Occupied)
        {
            oldRoom.SetStatus(RoomStatus.Vacant, now);
        }

        // 3. Create new occupancy for the target room
        var note = OccupancyValidation.Clean(request.Note);
        var transferNote = string.IsNullOrWhiteSpace(note)
            ? $"Chuyển từ phòng {oldRoom.RoomCode}"
            : $"Chuyển từ phòng {oldRoom.RoomCode}. Ghi chú: {note}";

        var newOccupancy = new Occupancy(
            Guid.NewGuid(),
            newRoom.Id,
            resident.Id,
            transferDate,
            request.IsRepresentative,
            transferNote,
            oldOccupancy.Id,
            targetStatus,
            now);

        // The old stay is saved closed before the new one is inserted (one current room per resident); BR-23: a
        // roommate left in the old room takes over as its representative.
        await access.SaveDepartureAsync(oldOccupancy, wasRepresentative, now, cancellationToken, async () =>
        {
            await occupancyRepository.AddAsync(newOccupancy, cancellationToken);

            // 4. Update new room status
            if (targetStatus == OccupancyStatus.Active && newRoom.Status == RoomStatus.Vacant)
            {
                newRoom.SetStatus(RoomStatus.Occupied, now);
            }
        });
        return newOccupancy.ToResponse(newRoom, newHouse, resident);
    }
}
