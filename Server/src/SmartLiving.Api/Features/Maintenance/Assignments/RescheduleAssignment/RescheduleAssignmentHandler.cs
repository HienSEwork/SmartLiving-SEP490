using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed record RescheduleAssignmentRequest(DateTime? ScheduledAt);

public sealed class RescheduleAssignmentHandler(
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    IMaintenanceQuoteRepository quoteRepository,
    AssignmentSupportService assignments,
    TechnicianScheduleService schedule,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <summary>
    /// The owner gives the current technician a new time, for example when the resident agreed to the cost after the appointment
    /// had passed. Accepted work stays accepted, with its length, quote and consent.
    /// </summary>
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope, ASSIGNMENT_COMPLETED / INVALID_STATUS when the assignment is closed or the work has
    /// started, MSG02/MSG03 missing, past or unchanged time, SCHEDULE_OUTSIDE_HOURS, TECHNICIAN_TIME_CONFLICT / TECHNICIAN_BUSY.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid assignmentId,
        RescheduleAssignmentRequest request, CancellationToken cancellationToken)
    {
        var (assignment, scope) = await assignments.GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        AssignmentSupportService.EnsureStillOpen(assignment, "rescheduled");
        var scheduledAt = request.ScheduledAt
                          ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("appointment"), "scheduledAt");
        if (scheduledAt <= workflow.Now || scheduledAt == assignment.ScheduledAt)
        {
            throw MaintenanceRules.Invalid("scheduledAt");
        }
        var task = await taskRepository.GetByAssignmentAsync(assignment.Id, cancellationToken)
                   ?? throw BusinessException.NotFound("task");
        if (task.Progress is not (TaskProgress.Assigned or TaskProgress.Accepted))
        {
            throw TaskAccessService.InvalidTaskStatus("rescheduled", task.Progress);
        }
        var entity = await workflow.GetRequestAsync(assignment.RequestId, cancellationToken);
        TechnicianScheduleService.EnsureWorkingHours(scheduledAt, entity.Priority);
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);
        var accepted = task.Progress == TaskProgress.Accepted;
        int? duration = accepted ? assignment.DurationMinutes ?? MaintenanceAssignment.LegacyDurationMinutes : null;
        var previous = assignment.ScheduledAt;
        // Once the price is settled the new time is the repair date, not a change of the inspection.
        var price = QuoteService.LatestApproved(await quoteRepository.ListForRequestAsync(entity.Id, cancellationToken), assignment.Id);
        var repairDate = MaintenanceVisit.NeedsRepairDate(task.Progress, previous, price);
        var visit = MaintenanceVisit.PurposeOf(assignment.QuoteRequired, task.Progress, scheduledAt, price) == MaintenanceVisit.Inspection
            ? "kiểm tra" : "sửa chữa";

        // The check and the save run under the technician's lock (see TechnicianScheduleService.LockAsync).
        using (await TechnicianScheduleService.LockAsync(technician?.UserId, cancellationToken))
        {
            await schedule.EnsureCanMoveAsync(technician?.UserId, scheduledAt, duration, assignment.Id, cancellationToken);
            var now = workflow.Now;
            assignment.Reschedule(scheduledAt, now);
            entity.ChangeStatus(entity.Status, now);     // touches the request, so a simultaneous change fails the RowVersion check
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.Rescheduled, entity.Status,
                repairDate ? $"Hẹn ngày sửa: {TechnicianScheduleService.Local(scheduledAt)}"
                : previous is { } before
                    ? $"Từ {TechnicianScheduleService.Local(before)} sang {TechnicianScheduleService.Local(scheduledAt)}"
                    : TechnicianScheduleService.Local(scheduledAt),
                actor.UserId, cancellationToken);
            await workflow.SaveAsync(cancellationToken);
        }

        // CR12: notify only once the change is committed; a failure is only logged.
        var title = repairDate ? "Đã hẹn ngày sửa" : $"Đã {(previous is null ? "đặt" : "đổi")} giờ hẹn {visit}";
        var message = $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: lịch hẹn {visit} lúc {TechnicianScheduleService.Local(scheduledAt)}.";
        await workflow.DeliverAsync(entity.Id,
            [new(technician?.UserId, title, message), new(scope.ResidentUserId, title, message)],
            cancellationToken);
        if (duration is { } minutes && technician?.UserId is { } technicianUserId)
        {
            await schedule.NotifyDisplacedAsync(technicianUserId, scheduledAt, minutes, assignment.Id, cancellationToken);
        }
        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
