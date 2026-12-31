using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-53. Quote requirement and cost limit apply to the new assignment (the screen pre-fills the current values).</summary>
public sealed record ReassignTechnicianRequest(
    Guid? TechnicianId, DateTime? ScheduledAt, string? Note, string? Reason, bool QuoteRequired = false, decimal? CostLimit = null);

public sealed class ReassignTechnicianHandler(
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    QuoteService quotes,
    AssignmentSupportService assignments,
    TechnicianScheduleService schedule,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope, ASSIGNMENT_COMPLETED / INVALID_STATUS when the assignment is closed (BR-32),
    /// MSG02/MSG03 invalid input or the same technician, TECHNICIAN_INACTIVE / UNAVAILABLE / NO_ACCOUNT (BR-33),
    /// TECHNICIAN_TIME_CONFLICT when the new technician already has accepted work at that time (with any owner),
    /// TECHNICIAN_BUSY when they entered that time as busy,
    /// SCHEDULE_OUTSIDE_HOURS outside working hours (evenings only for urgent requests).
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid assignmentId,
        ReassignTechnicianRequest request, CancellationToken cancellationToken)
    {
        var (current, scope) = await assignments.GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        AssignmentSupportService.EnsureStillOpen(current, "reassigned");
        var (scheduledAt, note, costLimit) = assignments.ValidateAssignment(request.TechnicianId, request.ScheduledAt, request.Note,
            request.CostLimit);
        var reason = MaintenanceRules.Optional(request.Reason, "reason", 300);
        if (request.TechnicianId == current.TechnicianId)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Choose a different technician.", "technicianId");
        }

        var entity = await workflow.GetRequestAsync(current.RequestId, cancellationToken);
        TechnicianScheduleService.EnsureWorkingHours(scheduledAt, entity.Priority);
        var currentTask = await taskRepository.GetByAssignmentAsync(current.Id, cancellationToken);
        var previous = await technicianRepository.GetByIdAsync(current.TechnicianId, cancellationToken);
        var technician = await assignments.GetAssignableTechnicianAsync(request.TechnicianId!.Value, scope.OwnerId, cancellationToken);
        var from = entity.Status;
        // The schedule check and the save run under the new technician's lock (see TechnicianScheduleService.LockAsync).
        using var booking = await TechnicianScheduleService.LockAsync(technician.UserId, cancellationToken);
        await schedule.EnsureFreeAsync(technician.UserId, scheduledAt, cancellationToken);
        await workflow.InTransactionAsync(async ct =>
        {
            // The unique "one active assignment per request" index requires closing the old one first.
            var now = workflow.Now;
            current.Close(AssignmentStatus.Reassigned, now);
            currentTask?.Cancel(now);
            await quotes.CancelPendingAsync(current.Id, now, ct);     // an undecided quote of the previous technician lapses
            await workflow.SaveInsideTransactionAsync(ct);

            var assignment = await assignments.CreateAssignmentAsync(entity, technician, actor.UserId, scheduledAt, note,
                request.QuoteRequired, costLimit, ct);
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.Reassigned, from,
                AssignmentSupportService.WithNote($"Chuyển từ {previous?.FullName} sang {technician.FullName}", reason), actor.UserId, ct);
        }, cancellationToken);

        // CR12: notify only once the transaction has committed; a failure is only logged.
        var appointment = AssignmentSupportService.AppointmentText(request.QuoteRequired, scheduledAt);
        await workflow.DeliverAsync(entity.Id,
        [
            new(previous?.UserId, "Công việc đã được chuyển giao",
                $"{entity.RequestNo} - {entity.Title} đã được giao cho kỹ thuật viên khác."),
            new(technician.UserId, "Bạn được giao việc", $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}.{appointment}"),
            new(scope.ResidentUserId, "Đã đổi kỹ thuật viên phụ trách",
                $"{entity.RequestNo} nay do kỹ thuật viên {technician.FullName} phụ trách.{appointment}"),
        ], cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
