using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class AcceptTaskHandler(TaskAccessService tasks, MaintenanceWorkflowService workflow)
{
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId, CancellationToken cancellationToken)
    {
        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, request) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        if (task.Progress != TaskProgress.Assigned)
        {
            throw TaskAccessService.InvalidTaskStatus("accepted", task.Progress);
        }
        var scope = await workflow.GetScopeAsync(request.Id, cancellationToken);

        var now = workflow.Now;
        var from = request.Status;
        task.Accept(now);
        request.ChangeStatus(MaintenanceRequestStatus.Accepted, now);
        await workflow.AddEventAsync(request, row.AssignmentId, MaintenanceEventAction.Accepted, from, null, actor.UserId, cancellationToken);
        var message = $"{request.RequestNo} - {request.Title}, phòng {scope.RoomCode}: kỹ thuật viên đã nhận việc.";
        await workflow.NotifyAsync(scope.OwnerId, "Kỹ thuật viên đã nhận việc", message, request.Id, cancellationToken);
        await workflow.NotifyAsync(scope.ResidentUserId, "Kỹ thuật viên đã nhận việc", message, request.Id, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
