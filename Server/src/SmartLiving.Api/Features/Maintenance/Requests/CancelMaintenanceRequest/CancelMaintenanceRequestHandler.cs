using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class CancelMaintenanceRequestHandler(MaintenanceWorkflowService workflow, MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">NOT_FOUND outside the resident's scope, MSG03 reason too long, INVALID_STATUS unless Pending (BR-31).</exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, CancelReasonRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsResidentOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var reason = MaintenanceRules.Optional(request.Reason, "reason", 300);

        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending)
        {
            throw MaintenanceRules.InvalidStatus("cancelled", entity.Status);
        }

        var from = entity.Status;
        entity.Cancel(reason, workflow.Now);
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Cancelled, from, reason, actor.UserId, cancellationToken);
        await workflow.AuditAsync(MaintenanceAuditAction.RequestCancelled, entity, actor.UserId,
            reason is null ? entity.RequestNo : $"{entity.RequestNo}: {reason}", cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: the cancellation is committed first; a notification failure is only logged.
        await workflow.DeliverAsync(entity.Id,
            [new(scope.OwnerId, "Yêu cầu sửa chữa đã hủy", $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode} đã được cư dân hủy.")],
            cancellationToken);
        return await details.GetAsync(actor, id, cancellationToken);
    }
}
