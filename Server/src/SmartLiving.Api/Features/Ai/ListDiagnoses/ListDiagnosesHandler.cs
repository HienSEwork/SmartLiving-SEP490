using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class ListDiagnosesHandler(
    IAiDiagnosisRepository diagnoses,
    IResidentRepository residents,
    IMiniHouseRepository houses,
    IRoomRepository rooms)
{
    public async Task<IReadOnlyList<AiDiagnosisResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        IReadOnlyList<AiDiagnosis> found;
        if (actor.Role == AppRoles.Owner)
        {
            var houseIds = (await houses.FindAsync(h => h.OwnerId == actor.UserId, cancellationToken)).Select(h => h.Id).ToList();
            var roomIds = (await rooms.FindAsync(r => houseIds.Contains(r.MiniHouseId), cancellationToken)).Select(r => r.Id).ToList();
            found = roomIds.Count == 0 ? [] : await diagnoses.FindAsync(d => roomIds.Contains(d.RoomId), cancellationToken);
        }
        else
        {
            var ids = (await residents.FindAsync(r => r.UserId == actor.UserId, cancellationToken)).Select(r => r.Id).ToList();
            found = ids.Count == 0 ? [] : await diagnoses.FindAsync(d => ids.Contains(d.ResidentId), cancellationToken);
        }
        return found.OrderByDescending(d => d.CreatedAt).Select(AiDiagnosisResponse.From).ToList();
    }
}
