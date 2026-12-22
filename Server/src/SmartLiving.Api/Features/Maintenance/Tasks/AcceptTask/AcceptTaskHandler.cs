using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-57. <see cref="DurationMinutes"/>: how long the technician expects the work to take, required, 30 minutes to 8 hours.</summary>
public sealed record AcceptTaskRequest(int? DurationMinutes);

public sealed class AcceptTaskHandler(TaskAccessService tasks, IMaintenanceAssignmentRepository assignmentRepository,
    TechnicianScheduleService schedule, MaintenanceWorkflowService workflow)
{
    /// <exception cref="BusinessException">
    /// TASK_NOT_ASSIGNED_TO_YOU (BR-34), TASK_CLOSED, INVALID_STATUS unless waiting to be accepted,
    /// MSG02/MSG03 missing or invalid duration,
    /// TECHNICIAN_TIME_CONFLICT when the work does not fit next to other work already accepted (with any owner),
    /// TECHNICIAN_BUSY when it overlaps a time they entered as busy.
    /// </exception>
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId, AcceptTaskRequest request,
        CancellationToken cancellationToken)
    {
        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        if (task.Progress != TaskProgress.Assigned)
        {
            throw TaskAccessService.InvalidTaskStatus("accepted", task.Progress);
        }
        var duration = request.DurationMinutes
                       ?? throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập thời gian làm dự kiến.", "durationMinutes");
        if (duration is < MaintenanceAssignment.MinDurationMinutes or > MaintenanceAssignment.MaxDurationMinutes)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Thời gian làm phải từ 30 phút đến 8 giờ.", "durationMinutes");
        }
        var scope = await workflow.GetScopeAsync(entity.Id, cancellationToken);
        var assignment = await assignmentRepository.GetByIdAsync(row.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");

        // Two owners may have booked the same time before either task was accepted; the first one accepted wins. The
        // check and the save run under the technician's lock, so two acceptances at the same moment cannot both pass.
        using (await TechnicianScheduleService.LockAsync(actor.UserId, cancellationToken))
        {
            await schedule.EnsureFitsAsync(actor.UserId, row.ScheduledAt, duration, row.AssignmentId, cancellationToken);
            var now = workflow.Now;
            var from = entity.Status;
            task.Accept(now);
            assignment.Accept(duration, now);
            entity.ChangeStatus(MaintenanceRequestStatus.Accepted, now);
            await workflow.AddEventAsync(entity, row.AssignmentId, MaintenanceEventAction.Accepted, from, null, actor.UserId, cancellationToken);
            await workflow.SaveAsync(cancellationToken);
        }

        // CR12 (AC-05): notify only once the acceptance is committed; a failure is only logged.
        var message = $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: kỹ thuật viên đã nhận việc.";
        await workflow.DeliverAsync(entity.Id,
            [new(scope.OwnerId, "Kỹ thuật viên đã nhận việc", message), new(scope.ResidentUserId, "Kỹ thuật viên đã nhận việc", message)],
            cancellationToken);

        // Other bookings of this technician that no longer fit (with any owner) can no longer be accepted: tell their owners.
        await schedule.NotifyDisplacedAsync(actor.UserId, row.ScheduledAt, duration, row.AssignmentId, cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
