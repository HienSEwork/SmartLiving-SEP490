using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class CompleteTaskHandler(
    IMaintenanceAssignmentRepository assignmentRepository, TaskAccessService tasks, QuoteService quotes,
    MaintenanceWorkflowService workflow)
{
    private const string Success = "Success";
    private const string Failed = "Failed";

    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid input (BR-35: result, and a reason for a failed outcome), TASK_NOT_ASSIGNED_TO_YOU,
    /// TASK_CLOSED, TASK_NOT_ACCEPTED or INVALID_STATUS (BR-34), QUOTE_REQUIRED / QUOTE_NOT_APPROVED when the owner required
    /// an approved quote first.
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
        MaintenanceRules.ValidateImages(images, "images");
        if (succeeded && images.Count == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Attach at least one photo of the finished repair.", "images");
        }

        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        TaskAccessService.EnsureAccepted(task, "completed");
        // The price gate (quote approved, resident agreed) applies to a repair; "could not repair" can always be reported.
        if (succeeded)
        {
            await quotes.EnsureApprovedWhenRequiredAsync(row.AssignmentId, row.QuoteRequired, cancellationToken);
        }
        var assignment = await assignmentRepository.GetByIdAsync(row.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        var scope = await workflow.GetScopeAsync(entity.Id, cancellationToken);

        var now = workflow.Now;
        var from = entity.Status;
        task.Finish(succeeded, result, failureReason, now);
        assignment.Close(AssignmentStatus.Completed, now);
        if (succeeded)
        {
            entity.Complete(now);
        }
        else
        {
            entity.ReturnToPending(now);
        }
        var entry = await workflow.AddEventAsync(entity, assignment.Id,
            succeeded ? MaintenanceEventAction.Completed : MaintenanceEventAction.Failed, from,
            succeeded ? result : $"{result}. Lý do: {failureReason}", actor.UserId, cancellationToken);
        await workflow.StoreImagesAsync(images, entity.Id, AttachmentStage.After, actor.UserId, entry.Id, cancellationToken);

        await workflow.SaveAsync(cancellationToken);

        // CR12 (AC-05): notify only once the result is committed; a failure is only logged.
        var title = succeeded ? "Yêu cầu sửa chữa đã hoàn thành" : "Sửa chữa không thành công";
        var message = $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: {(succeeded ? result : failureReason)}";
        await workflow.DeliverAsync(entity.Id,
        [
            new(scope.OwnerId, succeeded ? title : "Sửa chữa không thành công, cần giao thợ khác",
                succeeded ? message : $"{message}. Yêu cầu đã quay về Chờ phân công."),
            new(scope.ResidentUserId, title, succeeded ? message : $"{message}. Chủ nhà sẽ sắp xếp kỹ thuật viên khác."),
        ], cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
