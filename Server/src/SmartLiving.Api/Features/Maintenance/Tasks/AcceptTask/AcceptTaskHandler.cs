using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class AcceptTaskHandler(TaskAccessService tasks, MaintenanceWorkflowService workflow)
{
    /// <exception cref="BusinessException">TASK_NOT_ASSIGNED_TO_YOU (BR-34), TASK_CLOSED, INVALID_STATUS unless waiting to be accepted.</exception>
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
        await workflow.SaveAsync(cancellationToken);

        // CR12 (AC-05): notify only once the acceptance is committed; a failure is only logged.
        var message = $"{request.RequestNo} - {request.Title}, phòng {scope.RoomCode}: kỹ thuật viên đã nhận việc.";
        await workflow.DeliverAsync(request.Id,
            [new(scope.OwnerId, "Kỹ thuật viên đã nhận việc", message), new(scope.ResidentUserId, "Kỹ thuật viên đã nhận việc", message)],
            cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
