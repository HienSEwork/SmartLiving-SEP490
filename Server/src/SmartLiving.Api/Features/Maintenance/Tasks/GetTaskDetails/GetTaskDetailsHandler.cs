using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class GetTaskDetailsHandler(TaskAccessService tasks)
{
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId, CancellationToken cancellationToken) =>
        await tasks.BuildDetailAsync(await tasks.GetMyTaskAsync(actor, taskId, cancellationToken), cancellationToken);
}
