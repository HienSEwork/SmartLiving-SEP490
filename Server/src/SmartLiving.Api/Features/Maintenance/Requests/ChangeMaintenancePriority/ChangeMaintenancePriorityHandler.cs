using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary><see cref="Priority"/>: Medium (normal), High or Urgent. <see cref="Reason"/> is required to lower it.</summary>
public sealed record ChangePriorityRequest(string? Priority, string? Reason = null);

/// <summary>
/// The owner corrects the priority the resident chose, while the request is still being handled (Pending … InProgress).
/// Raising it to High or Urgent sends the urgent alert like a new urgent request, once per level. From then on the resident
/// can no longer change the priority. Lowering it needs a reason, which the resident is notified of.
/// </summary>
public sealed class ChangeMaintenancePriorityHandler(MaintenanceWorkflowService workflow, MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">NOT_FOUND outside the owner's scope, MSG02/MSG03 invalid priority or a missing reason to lower it, INVALID_STATUS once finished.</exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, ChangePriorityRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var priority = MaintenanceRules.OneOf(request.Priority, MaintenancePriority.Choices, "priority")
                       ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("priority"), "priority");

        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending && !MaintenanceRequestStatus.IsAssigned(entity.Status))
        {
            throw MaintenanceRules.InvalidStatus("re-prioritised", entity.Status);
        }
        if (MaintenancePriority.Same(entity.Priority, priority))
        {
            return await details.GetAsync(actor, id, cancellationToken);
        }

        var previous = entity.Priority;
        var lowered = MaintenancePriority.Rank(priority) > MaintenancePriority.Rank(previous);
        var reason = lowered
            ? MaintenanceRules.Required(request.Reason, "reason", "reason", 300)
            : MaintenanceRules.Optional(request.Reason, "reason", 300);
        var change = $"Từ {MaintenanceRules.PriorityText(previous)} sang {MaintenanceRules.PriorityText(priority)}";
        entity.ChangePriority(priority, workflow.Now);
        var alert = entity.TakeUrgentAlert();
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.PriorityChanged, entity.Status,
            reason is null ? change : $"{change}. Lý do: {reason}", actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        if (alert)
        {
            await workflow.AlertUrgentAsync(entity, scope.MiniHouseName, scope.RoomCode, cancellationToken);
        }
        if (lowered)
        {
            await workflow.DeliverAsync(entity.Id, [new(scope.ResidentUserId, "Mức ưu tiên của yêu cầu đã được hạ",
                $"{entity.RequestNo} - {entity.Title}: {change[..1].ToLowerInvariant()}{change[1..]}. Lý do: {reason}")], cancellationToken);
        }
        return await details.GetAsync(actor, id, cancellationToken);
    }
}
