using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class RemoveMyBusyTimeHandler(ITechnicianBusyTimeRepository busyTimes, MaintenanceWorkflowService workflow)
{
    /// <exception cref="BusinessException">NOT_FOUND when the busy time does not exist or belongs to another technician.</exception>
    public async Task HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var entity = await busyTimes.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.UserId != actor.UserId)
        {
            throw BusinessException.NotFound("busy time");
        }
        busyTimes.Remove(entity);
        await workflow.SaveAsync(cancellationToken);
    }
}
