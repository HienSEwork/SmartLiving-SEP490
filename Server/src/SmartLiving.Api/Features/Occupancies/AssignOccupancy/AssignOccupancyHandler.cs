using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class AssignOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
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

        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == request.ResidentId, cancellationToken)
            ?? throw BusinessException.NotFound("Resident");

        OccupancyValidation.ValidateDates(request.CheckInDate, null);
        OccupancyValidation.ValidateNote(request.TempResidenceNote);

        await access.EnsureCapacityAsync(room, null, cancellationToken);
        await access.EnsureNoActiveResidentAsync(resident.Id, resident.FullName, null, cancellationToken);
        await access.EnsureSingleRepresentativeAsync(room.Id, room.RoomCode, request.IsRepresentative, null, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var occupancy = new Occupancy(
            Guid.NewGuid(),
            room.Id,
            resident.Id,
            request.CheckInDate,
            request.IsRepresentative,
            OccupancyValidation.Clean(request.TempResidenceNote),
            null,
            OccupancyStatus.Assigned,
            now);

        await occupancyRepository.AddAsync(occupancy, cancellationToken);
        await access.SaveAsync(cancellationToken);

        return occupancy.ToResponse(room, house, resident);
    }
}
