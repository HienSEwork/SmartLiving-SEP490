using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CheckOutOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    IOccupancyRepository occupancyRepository,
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

        if (occupancy.Status is not (OccupancyStatus.Active or OccupancyStatus.Assigned))
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "OCCUPANCY_ALREADY_FINISHED",
                $"Không thể trả phòng khi trạng thái là '{occupancy.Status}'. Chỉ có thể trả phòng cho trạng thái 'Active' hoặc 'Assigned'.");
        }

        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var checkOutDate = request.CheckOutDate ?? VietnamTime.DateOf(now);

        OccupancyValidation.ValidateDates(occupancy.CheckInDate, checkOutDate);
        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            OccupancyValidation.ValidateNote(request.Note);
        }

        var wasRepresentative = occupancy.IsRepresentative;
        occupancy.CheckOut(checkOutDate, now);
        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            var cleanNote = OccupancyValidation.Clean(request.Note);
            occupancy.UpdateDetails(occupancy.CheckInDate, checkOutDate, false,
                string.IsNullOrWhiteSpace(occupancy.TempResidenceNote) ? cleanNote : $"{occupancy.TempResidenceNote} | Check-out: {cleanNote}",
                now);
        }
        else
        {
            occupancy.SetRepresentative(false, now);
        }

        // A resident only exists while renting, so leaving the room ends the resident record (history is kept).
        resident?.Deactivate(now);

        // Other occupants still in the room; this stay is only changed in memory until SaveAsync.
        var remainingActiveCount = await occupancyRepository.CountActiveByRoomAsync(room.Id, occupancy.Id, cancellationToken);
        if (remainingActiveCount == 0 && room.Status == RoomStatus.Occupied)
        {
            room.SetStatus(RoomStatus.Vacant, now);
        }

        // BR-23: a roommate takes over as representative when the representative leaves.
        await access.SaveDepartureAsync(occupancy, wasRepresentative, now, cancellationToken);
        return occupancy.ToResponse(room, house, resident);
    }
}
