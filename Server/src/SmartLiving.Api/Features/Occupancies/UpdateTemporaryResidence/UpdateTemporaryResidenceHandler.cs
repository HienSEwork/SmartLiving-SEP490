using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>UC-27: the registration with the police is often done after the move-in, so the note can be updated while the stay lasts.</summary>
public sealed class UpdateTemporaryResidenceHandler(SmartLivingDbContext context, OccupancyAccessService access,
    OccupancyHistoryService history, TimeProvider clock)
{
    public async Task<OccupancyResponse> HandleAsync(Guid id, UpdateTemporaryResidenceRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(id, actorId, isAdmin, cancellationToken);
        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        if (occupancy.Status is not (OccupancyStatus.Active or OccupancyStatus.Assigned))
        {
            throw new BusinessException(ErrorKind.Conflict, "OCCUPANCY_ALREADY_FINISHED", "Lượt lưu trú này đã kết thúc trước đó.");
        }
        OccupancyValidation.ValidateNote(request.Note);

        var note = OccupancyValidation.Clean(request.Note);
        if (note != occupancy.TempResidenceNote)
        {
            occupancy.UpdateDetails(occupancy.CheckInDate, occupancy.CheckOutDate, occupancy.IsRepresentative, note, clock.GetUtcNow().UtcDateTime);
            await history.RecordAsync(ResidentHistory.TempResidenceUpdated, occupancy.ResidentId,
                OccupancyHistoryService.Place(room, house, note ?? "—"), actorId, cancellationToken);
            await access.SaveAsync(cancellationToken);
        }
        return occupancy.ToResponse(room, house, await context.Set<Resident>().FindAsync([occupancy.ResidentId], cancellationToken));
    }
}
