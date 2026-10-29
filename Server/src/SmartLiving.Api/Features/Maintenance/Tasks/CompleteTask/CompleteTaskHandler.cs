using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class CompleteTaskHandler(
    IMaintenanceAssignmentRepository assignmentRepository, TaskAccessService tasks, MaintenanceWorkflowService workflow)
{
    private const string Success = "Success";
    private const string Failed = "Failed";

    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid input (BR-35: result, and a reason for a failed outcome), TASK_NOT_ASSIGNED_TO_YOU,
    /// TASK_CLOSED, TASK_NOT_ACCEPTED or INVALID_STATUS (BR-34).
    /// </exception>
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId,
        CompleteTaskRequest request, IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var outcome = MaintenanceRules.OneOf(request.Outcome, [Success, Failed], "outcome")
                      ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("outcome"), "outcome");
        var result = MaintenanceRules.Required(request.Result, "result", "result", 500);
        var succeeded = outcome == Success;
        var failureReason = succeeded
            ? null
            : MaintenanceRules.Required(request.FailureReason, "failureReason", "failure reason", 500);
        var materialAdvance = ValidCost(request.MaterialCost, "materialCost");
        MaintenanceRules.ValidateImages(images, "images");

        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        TaskAccessService.EnsureAccepted(task, "completed");
        var assignment = await assignmentRepository.GetByIdAsync(row.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        var scope = await workflow.GetScopeAsync(entity.Id, cancellationToken);

        var now = workflow.Now;
        var from = entity.Status;
        task.Finish(succeeded, result, failureReason, materialAdvance, now);
        assignment.Close(AssignmentStatus.Completed, now);
        entity.Complete(now);
        var entry = await workflow.AddEventAsync(entity, assignment.Id,
            succeeded ? MaintenanceEventAction.Completed : MaintenanceEventAction.Failed, from,
            succeeded ? result : $"{result}. Lý do: {failureReason}", actor.UserId, cancellationToken);
        await workflow.StoreImagesAsync(images, entity.Id, AttachmentStage.After, actor.UserId, entry.Id, cancellationToken);

        await workflow.SaveAsync(cancellationToken);

        // CR12 (AC-05): notify only once the result is committed; a failure is only logged.
        var title = succeeded ? "Yêu cầu sửa chữa đã hoàn thành" : "Sửa chữa không thành công";
        var message = $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: {(succeeded ? result : failureReason)}";
        await workflow.DeliverAsync(entity.Id, [new(scope.OwnerId, title, message), new(scope.ResidentUserId, title, message)],
            cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }

    private static decimal? ValidCost(decimal? value, string field) =>
        value is < 0 or > 1_000_000_000_000m ? throw MaintenanceRules.Invalid(field) : value;
}
