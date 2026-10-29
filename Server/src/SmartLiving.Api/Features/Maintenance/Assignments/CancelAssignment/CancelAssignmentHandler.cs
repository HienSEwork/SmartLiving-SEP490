using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class CancelAssignmentHandler(
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    QuoteService quotes,
    AssignmentSupportService assignments,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope, ASSIGNMENT_COMPLETED / INVALID_STATUS when the assignment is closed (BR-32),
    /// MSG03 reason too long.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid assignmentId,
        CancelReasonRequest request, CancellationToken cancellationToken)
    {
        var (assignment, scope) = await assignments.GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        AssignmentSupportService.EnsureStillOpen(assignment, "cancelled");
        var reason = MaintenanceRules.Optional(request.Reason, "reason", 300);

        var entity = await workflow.GetRequestAsync(assignment.RequestId, cancellationToken);
        var task = await taskRepository.GetByAssignmentAsync(assignment.Id, cancellationToken);
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);

        var now = workflow.Now;
        var from = entity.Status;
        assignment.Close(AssignmentStatus.Cancelled, now);
        task?.Cancel(now);
        await quotes.CancelPendingAsync(assignment.Id, now, cancellationToken);
        entity.ChangeStatus(MaintenanceRequestStatus.Pending, now);
        await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.AssignmentCancelled, from, reason, actor.UserId,
            cancellationToken);
        await workflow.AuditAsync(MaintenanceAuditAction.AssignmentCancelled, entity, actor.UserId,
            AssignmentSupportService.WithNote($"{entity.RequestNo}: {technician?.FullName}", reason), cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the change is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(technician?.UserId, "Công việc đã bị hủy phân công",
                AssignmentSupportService.WithNote($"{entity.RequestNo} - {entity.Title} không còn được giao cho bạn.", reason)),
            new(scope.ResidentUserId, "Yêu cầu đang chờ phân công lại",
                $"{entity.RequestNo} - {entity.Title}: chủ nhà đã huỷ phân công và sẽ sắp xếp kỹ thuật viên khác."),
        ], cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
