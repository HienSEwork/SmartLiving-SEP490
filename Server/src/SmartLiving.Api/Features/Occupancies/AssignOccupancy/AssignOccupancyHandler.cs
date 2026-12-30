using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class AssignOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    OccupancyHistoryService history,
    IOccupancyRepository occupancyRepository,
    TimeProvider clock)
{
    public async Task<OccupancyResponse> HandleAsync(
        AssignOccupancyRequest request,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var (room, house) = await access.AuthorizeRoomAsync(request.RoomId, actorId, isAdmin, cancellationToken);
        OccupancyValidation.EnsureOpenForArrival(room, house);

        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == request.ResidentId, cancellationToken)
            ?? throw BusinessException.NotFound("Resident");

        // BR-19: only a resident of the same owner, and only one still active, can be given a room.
        if (resident.OwnerId != house.OwnerId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "RESIDENT_ACCESS_DENIED", "Cư dân này không thuộc nhà trọ của bạn.", "residentId");
        }
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_INACTIVE", "Cư dân đã ngưng hoạt động, không thể xếp phòng.", "residentId");
        }

        OccupancyValidation.ValidateDates(request.CheckInDate, null);
        OccupancyValidation.ValidateNote(request.TempResidenceNote);

        await access.EnsureCapacityAsync(room, null, cancellationToken);
        await access.EnsureNoActiveResidentAsync(resident.Id, resident.FullName, null, cancellationToken);
        await access.EnsureAfterLastStayAsync(resident.Id, request.CheckInDate, cancellationToken);
        var (represents, _) = await access.DecideRepresentativeAsync(room, movesInNow: false, request.IsRepresentative, null, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var occupancy = new Occupancy(
            Guid.NewGuid(),
            room.Id,
            resident.Id,
            request.CheckInDate,
            represents,
            OccupancyValidation.Clean(request.TempResidenceNote),
            null,
            OccupancyStatus.Assigned,
            now);

        await occupancyRepository.AddAsync(occupancy, cancellationToken);
        await history.RecordAsync(ResidentHistory.Assigned, resident.Id,
            OccupancyHistoryService.Place(room, house, $"{request.CheckInDate:dd/MM/yyyy}"), actorId, cancellationToken);
        if (represents)
        {
            await history.RepresentativeChangedAsync(null, occupancy, room, house, actorId, leaving: false, cancellationToken);
        }
        await access.SaveAsync(cancellationToken);

        return occupancy.ToResponse(room, house, resident);
    }
}
