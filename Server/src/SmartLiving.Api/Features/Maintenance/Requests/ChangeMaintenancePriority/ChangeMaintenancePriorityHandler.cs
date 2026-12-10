using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary><see cref="Priority"/>: Low, Medium, High or Urgent.</summary>
public sealed record ChangePriorityRequest(string? Priority);

/// <summary>
/// The owner corrects the priority the resident chose, while the request is still being handled (Pending … InProgress).
/// Raising it to High or Urgent sends the urgent alert like a new urgent request.
/// </summary>
public sealed class ChangeMaintenancePriorityHandler(MaintenanceWorkflowService workflow, MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">NOT_FOUND outside the owner's scope, MSG02/MSG03 invalid priority, INVALID_STATUS once finished.</exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, ChangePriorityRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var priority = MaintenanceRules.OneOf(request.Priority, MaintenancePriority.All, "priority")
                       ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("priority"), "priority");

        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending && !MaintenanceRequestStatus.IsAssigned(entity.Status))
        {
            throw MaintenanceRules.InvalidStatus("re-prioritised", entity.Status);
        }
        if (entity.Priority == priority)
        {
            return await details.GetAsync(actor, id, cancellationToken);
        }

        var previous = entity.Priority;
        entity.ChangePriority(priority, workflow.Now);
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.PriorityChanged, entity.Status,
            $"Từ {MaintenanceRules.PriorityText(previous)} sang {MaintenanceRules.PriorityText(priority)}", actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        await workflow.AlertUrgentAsync(entity, scope.MiniHouseName, scope.RoomCode, previous, cancellationToken);
        return await details.GetAsync(actor, id, cancellationToken);
    }
}
