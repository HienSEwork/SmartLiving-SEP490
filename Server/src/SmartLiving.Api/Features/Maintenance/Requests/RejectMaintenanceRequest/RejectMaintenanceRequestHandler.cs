using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// The owner turns down a request that should not be handled (a duplicate, not a fault, not the owner's duty). Only while it
/// is Pending (no technician working on it); a reason is required and shown to the resident.
/// </summary>
public sealed class RejectMaintenanceRequestHandler(MaintenanceWorkflowService workflow, MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">NOT_FOUND outside the owner's scope, MSG02 missing reason, INVALID_STATUS unless Pending.</exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, CancelReasonRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var reason = MaintenanceRules.Required(request.Reason, "reason", "reason", 300);

        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending)
        {
            throw MaintenanceRules.InvalidStatus("rejected", entity.Status);
        }

        var from = entity.Status;
        entity.Reject(reason, workflow.Now);
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Rejected, from, reason, actor.UserId, cancellationToken);
        await workflow.AuditAsync(MaintenanceAuditAction.RequestRejected, entity, actor.UserId, $"{entity.RequestNo}: {reason}",
            cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: the rejection is committed first; a notification failure is only logged.
        await workflow.DeliverAsync(entity.Id,
            [new(scope.ResidentUserId, "Yêu cầu sửa chữa bị từ chối", $"{entity.RequestNo} - {entity.Title}: {reason}")],
            cancellationToken);
        return await details.GetAsync(actor, id, cancellationToken);
    }
}
