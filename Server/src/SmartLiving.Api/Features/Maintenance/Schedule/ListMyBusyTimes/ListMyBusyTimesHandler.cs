using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class ListMyBusyTimesHandler(ITechnicianBusyTimeRepository busyTimes, MaintenanceWorkflowService workflow)
{
    public async Task<IReadOnlyList<MyBusyTimeResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken) =>
        (await busyTimes.ListOverlappingAsync(actor.UserId, workflow.Now, DateTime.MaxValue, cancellationToken))
        .Select(MyBusyTimeResponse.Of).ToList();
}
