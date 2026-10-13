using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class CancelAssignmentHandler(
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    AssignmentSupportService assignments,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid assignmentId,
        CancelReasonRequest request, CancellationToken cancellationToken)
    {
        var (assignment, _) = await assignments.GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        AssignmentSupportService.EnsureStillOpen(assignment, "cancelled");
        var reason = MaintenanceRules.Optional(request.Reason, "reason", 300);

        var entity = await workflow.GetRequestAsync(assignment.RequestId, cancellationToken);
        var task = await taskRepository.GetByAssignmentAsync(assignment.Id, cancellationToken);
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);

        var now = workflow.Now;
        var from = entity.Status;
        assignment.Close(AssignmentStatus.Cancelled, now);
        task?.Cancel(now);
        entity.ChangeStatus(MaintenanceRequestStatus.Pending, now);
        await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.AssignmentCancelled, from, reason, actor.UserId,
            cancellationToken);
        await workflow.NotifyAsync(technician?.UserId, "Công việc đã bị hủy phân công",
            AssignmentSupportService.WithNote($"{entity.RequestNo} - {entity.Title} không còn được giao cho bạn.", reason), entity.Id, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
