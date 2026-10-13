using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-53.</summary>
public sealed record ReassignTechnicianRequest(Guid? TechnicianId, DateTime? ScheduledAt, string? Note, string? Reason);

public sealed class ReassignTechnicianHandler(
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    AssignmentSupportService assignments,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid assignmentId,
        ReassignTechnicianRequest request, CancellationToken cancellationToken)
    {
        var (current, scope) = await assignments.GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        AssignmentSupportService.EnsureStillOpen(current, "reassigned");
        var (scheduledAt, note) = assignments.ValidateAssignment(request.TechnicianId, request.ScheduledAt, request.Note);
        var reason = MaintenanceRules.Optional(request.Reason, "reason", 300);
        if (request.TechnicianId == current.TechnicianId)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Choose a different technician.", "technicianId");
        }

        var entity = await workflow.GetRequestAsync(current.RequestId, cancellationToken);
        var currentTask = await taskRepository.GetByAssignmentAsync(current.Id, cancellationToken);
        var previous = await technicianRepository.GetByIdAsync(current.TechnicianId, cancellationToken);
        var technician = await assignments.GetAssignableTechnicianAsync(request.TechnicianId!.Value, scope.OwnerId, cancellationToken);

        var from = entity.Status;
        await workflow.InTransactionAsync(async ct =>
        {
            // The unique "one active assignment per request" index requires closing the old one first.
            var now = workflow.Now;
            current.Close(AssignmentStatus.Reassigned, now);
            currentTask?.Cancel(now);
            await workflow.SaveInsideTransactionAsync(ct);

            var assignment = await assignments.CreateAssignmentAsync(entity, technician, actor.UserId, scheduledAt, note, ct);
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.Reassigned, from,
                AssignmentSupportService.WithNote($"Chuyển từ {previous?.FullName} sang {technician.FullName}", reason), actor.UserId, ct);
            await workflow.NotifyAsync(previous?.UserId, "Công việc đã được chuyển giao",
                $"{entity.RequestNo} - {entity.Title} đã được giao cho kỹ thuật viên khác.", entity.Id, ct);
            await workflow.NotifyAsync(technician.UserId, "Bạn được giao việc",
                $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}.", entity.Id, ct);
        }, cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
