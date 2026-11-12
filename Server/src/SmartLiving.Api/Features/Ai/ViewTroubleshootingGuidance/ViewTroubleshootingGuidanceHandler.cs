using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class ViewTroubleshootingGuidanceHandler(
    IAiDiagnosisRepository diagnoses,
    IResidentRepository residents,
    IMiniHouseRepository houses,
    IRoomRepository rooms)
{
    public async Task<AiDiagnosisResponse> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var diagnosis = await diagnoses.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("AI diagnosis");
        var allowed = actor.Role == AppRoles.Owner
            ? await OwnsRoomAsync(actor.UserId, diagnosis.RoomId, cancellationToken)
            : (await residents.GetByIdAsync(diagnosis.ResidentId, cancellationToken))?.UserId == actor.UserId;
        return allowed ? AiDiagnosisResponse.From(diagnosis) : throw BusinessException.NotFound("AI diagnosis");
    }

    private async Task<bool> OwnsRoomAsync(Guid ownerId, Guid roomId, CancellationToken cancellationToken)
    {
        var room = await rooms.GetByIdAsync(roomId, cancellationToken);
        var house = room is null ? null : await houses.GetByIdAsync(room.MiniHouseId, cancellationToken);
        return house?.OwnerId == ownerId;
    }
}
