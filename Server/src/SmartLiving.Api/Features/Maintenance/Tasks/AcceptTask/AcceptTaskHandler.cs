using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class AcceptTaskHandler(TaskAccessService tasks, TechnicianScheduleService schedule, MaintenanceWorkflowService workflow)
{
    /// <exception cref="BusinessException">
    /// TASK_NOT_ASSIGNED_TO_YOU (BR-34), TASK_CLOSED, INVALID_STATUS unless waiting to be accepted,
    /// TECHNICIAN_TIME_CONFLICT when the technician already accepted other work (with any owner) at that time.
    /// </exception>
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId, CancellationToken cancellationToken)
    {
        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, request) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        if (task.Progress != TaskProgress.Assigned)
        {
            throw TaskAccessService.InvalidTaskStatus("accepted", task.Progress);
        }
        var scope = await workflow.GetScopeAsync(request.Id, cancellationToken);

        // Two owners may have booked the same time before either task was accepted; the first one accepted wins. The
        // check and the save run under the technician's lock, so two acceptances at the same moment cannot both pass.
        using (await TechnicianScheduleService.LockAsync(actor.UserId, cancellationToken))
        {
            await schedule.EnsureFreeAsync(actor.UserId, row.ScheduledAt, row.AssignmentId, cancellationToken);
            var now = workflow.Now;
            var from = request.Status;
            task.Accept(now);
            request.ChangeStatus(MaintenanceRequestStatus.Accepted, now);
            await workflow.AddEventAsync(request, row.AssignmentId, MaintenanceEventAction.Accepted, from, null, actor.UserId, cancellationToken);
            await workflow.SaveAsync(cancellationToken);
        }

        // CR12 (AC-05): notify only once the acceptance is committed; a failure is only logged.
        var message = $"{request.RequestNo} - {request.Title}, phòng {scope.RoomCode}: kỹ thuật viên đã nhận việc.";
        await workflow.DeliverAsync(request.Id,
            [new(scope.OwnerId, "Kỹ thuật viên đã nhận việc", message), new(scope.ResidentUserId, "Kỹ thuật viên đã nhận việc", message)],
            cancellationToken);

        // Other bookings of this technician near that time (with any owner) can no longer be accepted: tell their owners.
        await schedule.NotifyDisplacedAsync(actor.UserId, row.ScheduledAt, row.AssignmentId, cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
