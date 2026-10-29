using Microsoft.EntityFrameworkCore;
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

        // BR-20: check-in needs an Active rental contract for the room (FE-22); roommates live under that contract.
        if (!await contracts.HasActiveForRoomAsync(occupancy.RoomId, cancellationToken))
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "CONTRACT_REQUIRED",
                "Phòng chưa có hợp đồng thuê đang hiệu lực. Vui lòng lập và kích hoạt hợp đồng trước khi nhận phòng.");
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
