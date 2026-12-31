using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-52. <see cref="QuoteRequired"/>: the technician must have a quote approved before the repair; <see cref="CostLimit"/>: optional amount (VND) the owner expects it to stay within.</summary>
public sealed record AssignTechnicianRequest(
    Guid? TechnicianId, DateTime? ScheduledAt, string? Note, bool QuoteRequired = false, decimal? CostLimit = null);

public sealed class AssignTechnicianHandler(
    IMaintenanceAssignmentRepository assignmentRepository,
    AssignmentSupportService assignments,
    TechnicianScheduleService schedule,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope or unknown technician, MSG02/MSG03 invalid input, INVALID_STATUS unless Pending
    /// and unassigned (BR-32), TECHNICIAN_INACTIVE, TECHNICIAN_UNAVAILABLE, TECHNICIAN_NO_ACCOUNT (BR-33),
    /// TECHNICIAN_TIME_CONFLICT when the technician already has accepted work at that time (with any owner),
    /// TECHNICIAN_BUSY when they entered that time as busy,
    /// SCHEDULE_OUTSIDE_HOURS outside working hours (evenings only for urgent requests).
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid requestId,
        AssignTechnicianRequest request, CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(requestId, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var (scheduledAt, note, costLimit) = assignments.ValidateAssignment(request.TechnicianId, request.ScheduledAt, request.Note,
            request.CostLimit);

        var entity = await workflow.GetRequestAsync(requestId, cancellationToken);
        TechnicianScheduleService.EnsureWorkingHours(scheduledAt, entity.Priority);
        if (entity.Status != MaintenanceRequestStatus.Pending
            || await assignmentRepository.GetActiveForRequestAsync(requestId, cancellationToken) is not null)
        {
            throw MaintenanceRules.InvalidStatus("assigned", entity.Status);
        }
        var technician = await assignments.GetAssignableTechnicianAsync(request.TechnicianId!.Value, scope.OwnerId, cancellationToken);
        // The schedule check and the save run under the technician's lock (see TechnicianScheduleService.LockAsync).
        using (await TechnicianScheduleService.LockAsync(technician.UserId, cancellationToken))
        {
            await schedule.EnsureFreeAsync(technician.UserId, scheduledAt, cancellationToken);
            var from = entity.Status;
            var assignment = await assignments.CreateAssignmentAsync(entity, technician, actor.UserId, scheduledAt, note,
                request.QuoteRequired, costLimit, cancellationToken);
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.Assigned, from,
                AssignmentSupportService.WithNote($"Giao cho {technician.FullName}", note), actor.UserId, cancellationToken);
            await workflow.SaveAsync(cancellationToken);
        }

        // CR12: the assignment is committed first; a notification failure is only logged.
        var appointment = AssignmentSupportService.AppointmentText(request.QuoteRequired, scheduledAt);
        await workflow.DeliverAsync(entity.Id,
        [
            new(technician.UserId, "Bạn được giao việc", $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}.{appointment}"),
            new(scope.ResidentUserId, "Yêu cầu sửa chữa đã được phân công",
                $"{entity.RequestNo} đã được giao cho kỹ thuật viên {technician.FullName}.{appointment}"),
        ], cancellationToken);

        return await details.GetAsync(actor, requestId, cancellationToken);
    }
}
