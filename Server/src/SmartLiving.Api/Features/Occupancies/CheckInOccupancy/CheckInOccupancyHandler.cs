using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CheckInOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    IContractRepository contracts,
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
        if (!await contracts.HasActiveCoveringAsync(occupancy.RoomId, checkInDate, cancellationToken))
        {
            throw OccupancyValidation.ContractNotInForce(room.RoomCode, checkInDate);
        }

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
