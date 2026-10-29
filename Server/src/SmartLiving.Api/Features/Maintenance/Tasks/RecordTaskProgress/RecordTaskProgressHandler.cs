using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class RecordTaskProgressHandler(TaskAccessService tasks, QuoteService quotes, MaintenanceWorkflowService workflow)
{
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId,
        TaskProgressRequest request, IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var note = MaintenanceRules.Required(request.Note, "note", "note", 1000);
        MaintenanceRules.ValidateImages(images, "images");
        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        TaskAccessService.EnsureAccepted(task, "updated");
        await quotes.EnsureApprovedWhenRequiredAsync(row.AssignmentId, row.QuoteRequired, cancellationToken);

        var from = entity.Status;
        task.RecordProgress(note, workflow.Now);
        if (entity.Status == MaintenanceRequestStatus.Accepted)
        {
            entity.ChangeStatus(MaintenanceRequestStatus.InProgress, workflow.Now);
        }
        var entry = await workflow.AddEventAsync(entity, row.AssignmentId, MaintenanceEventAction.Progress, from, note, actor.UserId,
            cancellationToken);
        await workflow.StoreImagesAsync(images, entity.Id, AttachmentStage.Before, actor.UserId, entry.Id, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
