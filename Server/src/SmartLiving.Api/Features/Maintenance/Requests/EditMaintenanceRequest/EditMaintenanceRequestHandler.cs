using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// UC-48. Every text field is replaced; <see cref="RemoveAttachmentIds"/> are report photos to delete and the new
/// images of the call are added, keeping at most <see cref="MaintenanceRules.MaxImages"/> report photos in total.
/// </summary>
public sealed record UpdateMaintenanceRequest(
    string? Category, string? Title, string? Description, string? Priority, DateTime? PreferredTime,
    IReadOnlyList<Guid>? RemoveAttachmentIds = null);

/// <summary>Multipart body of UC-48.</summary>
public sealed class UpdateMaintenanceRequestForm
{
    public string? Category { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public DateTime? PreferredTime { get; set; }
    public List<Guid>? RemoveAttachmentIds { get; set; }
    public IFormFileCollection? Images { get; set; }
}

public sealed class EditMaintenanceRequestHandler(
    IMaintenanceAssignmentRepository assignmentRepository, MaintenanceWorkflowService workflow, MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the resident's scope or unknown photo, MSG02/MSG03 invalid input or more than 5 photos,
    /// REQUEST_LOCKED once the request is no longer Pending or has a technician (BR-31), PRIORITY_LOCKED when the owner
    /// already set the priority.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, UpdateMaintenanceRequest request,
        IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsResidentOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var category = MaintenanceRules.Required(request.Category, "category", "category", 50);
        var title = MaintenanceRules.Required(request.Title, "title", "title", 200);
        var description = MaintenanceRules.Required(request.Description, "description", "description", 2000);
        var priority = MaintenanceRules.OneOf(request.Priority, MaintenancePriority.Choices, "priority") ?? MaintenancePriority.Medium;
        var now = workflow.Now;
        MaintenanceRules.ValidateImages(images, "images");

        // BR-31: after assignment the content is locked; only technician notes can be added.
        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending
            || await assignmentRepository.AnyAsync(a => a.RequestId == id && a.Status == AssignmentStatus.Active, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "REQUEST_LOCKED",
                "The request can only be edited while it is Pending and not yet assigned to a technician.");
        }

        // The form sends the stored time back: only a time the resident changes has to be in the future.
        var preferredTime = SameMinute(request.PreferredTime, entity.PreferredTime) ? entity.PreferredTime : request.PreferredTime;
        if (preferredTime is { } preferred && preferred != entity.PreferredTime && preferred <= now)
        {
            throw MaintenanceRules.Invalid("preferredTime");
        }
        if (!MaintenancePriority.Same(priority, entity.Priority) && await details.IsPrioritySetByOwnerAsync(id, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "PRIORITY_LOCKED",
                "The owner already set the priority of this request, so it can no longer be changed.", "priority");
        }

        var removeIds = (request.RemoveAttachmentIds ?? []).ToHashSet();
        var reportImages = await workflow.GetReportImagesAsync(id, removeIds, cancellationToken);
        var removed = reportImages.Where(a => removeIds.Contains(a.Id)).ToList();
        if (reportImages.Count - removed.Count + images.Count > MaintenanceRules.MaxImages)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03",
                $"A request can keep at most {MaintenanceRules.MaxImages} images.", "images");
        }

        var raised = MaintenancePriority.Rank(priority) < MaintenancePriority.Rank(entity.Priority);
        entity.UpdateContent(category, title, description, priority, preferredTime, now);
        var alert = entity.TakeUrgentAlert();
        workflow.RemoveImages(removed);
        await workflow.StoreImagesAsync(images, entity.Id, AttachmentStage.Report, actor.UserId, null, cancellationToken);
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Updated, entity.Status,
            ImageChangeNote(images.Count, removed.Count), actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);
        if (alert)
        {
            await workflow.AlertUrgentAsync(entity, scope.MiniHouseName, scope.RoomCode, cancellationToken);
        }
        // The Zalo chats belong to the operating team, so the owner is told in the app: once per level, like the alert.
        if (alert && raised)
        {
            await workflow.DeliverAsync(entity.Id, [new(scope.OwnerId, "Yêu cầu sửa chữa cần xử lý sớm",
                $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: cư dân đã nâng mức ưu tiên lên {MaintenanceRules.PriorityText(entity.Priority)}.")],
                cancellationToken);
        }
        return await details.GetAsync(actor, id, cancellationToken);
    }

    /// <summary>The web form works in minutes, so seconds are not a change.</summary>
    private static bool SameMinute(DateTime? left, DateTime? right) =>
        left is { } a && right is { } b && a.Ticks / TimeSpan.TicksPerMinute == b.Ticks / TimeSpan.TicksPerMinute;

    /// <summary>Timeline note of the photo changes; null when only the text changed.</summary>
    private static string? ImageChangeNote(int added, int removed) => (added, removed) switch
    {
        (0, 0) => null,
        (_, 0) => string.Create(CultureInfo.InvariantCulture, $"Thêm {added} ảnh."),
        (0, _) => string.Create(CultureInfo.InvariantCulture, $"Xoá {removed} ảnh."),
        _ => string.Create(CultureInfo.InvariantCulture, $"Thêm {added} ảnh, xoá {removed} ảnh."),
    };
}
