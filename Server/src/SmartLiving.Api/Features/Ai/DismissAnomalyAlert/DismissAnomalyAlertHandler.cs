using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class DismissAnomalyAlertHandler(
    IAiAnomalyAlertRepository alerts,
    IRoomRepository rooms,
    IMiniHouseRepository houses,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var alert = await alerts.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("anomaly alert");
        var room = await rooms.GetByIdAsync(alert.RoomId, cancellationToken);
        var house = room is null ? null : await houses.GetByIdAsync(room.MiniHouseId, cancellationToken);
        if (house?.OwnerId != actor.UserId)
        {
            throw BusinessException.NotFound("anomaly alert");
        }
        alert.Dismiss(actor.UserId, clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
