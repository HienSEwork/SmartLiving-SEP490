using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-48. Every field is replaced.</summary>
public sealed record UpdateMaintenanceRequest(
    string? Category, string? Title, string? Description, string? Priority, DateTime? PreferredTime);

public sealed class EditMaintenanceRequestHandler(
    IMaintenanceAssignmentRepository assignmentRepository, MaintenanceWorkflowService workflow, MaintenanceDetailService details)
{
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, UpdateMaintenanceRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsResidentOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var category = MaintenanceRules.Required(request.Category, "category", "category", 50);
        var title = MaintenanceRules.Required(request.Title, "title", "title", 200);
        var description = MaintenanceRules.Required(request.Description, "description", "description", 2000);
        var priority = MaintenanceRules.OneOf(request.Priority, MaintenancePriority.All, "priority") ?? MaintenancePriority.Medium;
        var now = workflow.Now;
        if (request.PreferredTime is { } preferred && preferred <= now)
        {
            throw MaintenanceRules.Invalid("preferredTime");
        }

        // BR-31: after assignment the content is locked; only technician notes can be added.
        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending
            || await assignmentRepository.AnyAsync(a => a.RequestId == id && a.Status == AssignmentStatus.Active, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "REQUEST_LOCKED",
                "The request can only be edited while it is Pending and not yet assigned to a technician.");
        }

        entity.UpdateContent(category, title, description, priority, request.PreferredTime, now);
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Updated, entity.Status, null, actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);
        return await details.GetAsync(actor, id, cancellationToken);
    }
}
