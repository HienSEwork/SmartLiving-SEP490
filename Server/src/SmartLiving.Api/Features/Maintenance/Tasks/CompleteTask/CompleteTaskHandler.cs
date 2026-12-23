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
    /// MSG02/MSG03 invalid input (BR-35: a result for a repair, a reason from the list for a failed outcome), TASK_NOT_ASSIGNED_TO_YOU,
    /// TASK_CLOSED, TASK_NOT_ACCEPTED or INVALID_STATUS (BR-34), QUOTE_REQUIRED / QUOTE_NOT_APPROVED when the owner required
    /// an approved quote first.
    /// </exception>
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId,
        CompleteTaskRequest request, IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var outcome = MaintenanceRules.OneOf(request.Outcome, [Success, Failed], "outcome")
                      ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("outcome"), "outcome");
        var succeeded = outcome == Success;
        var (failureCode, failureReason) = succeeded ? (null, null) : ReadFailure(request);
        // A failed visit is described by its reason; only a finished repair has a result to write.
        var result = succeeded
            ? MaintenanceRules.Required(request.Result, "result", "result", 500)
            : MaintenanceRules.Optional(request.Result, "result", 500);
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
        task.Finish(succeeded, result, failureReason, failureCode, now);
        assignment.Close(AssignmentStatus.Completed, now);
        // The task is over, so a quote the owner has not decided yet has nothing left to approve.
        await quotes.CancelPendingAsync(assignment.Id, now, cancellationToken);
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
            succeeded ? result : result is null ? failureReason : $"{result}. Lý do: {failureReason}", actor.UserId, cancellationToken);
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

    /// <summary>The chosen reason and the text shown everywhere: the reason's name followed by the technician's detail.</summary>
    private static (string Code, string Reason) ReadFailure(CompleteTaskRequest request)
    {
        var code = MaintenanceRules.OneOf(request.FailureCode, TaskFailureCode.All, "failureCode")
                   ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("failure reason"), "failureCode");
        var detail = TaskFailureCode.NeedsDetail(code)
            ? MaintenanceRules.Required(request.FailureReason, "failureReason", "failure detail", 400)
            : MaintenanceRules.Optional(request.FailureReason, "failureReason", 400);
        var label = MaintenanceRules.FailureText(code);
        return (code, code == TaskFailureCode.Other ? detail! : detail is null ? label : $"{label}: {detail}");
    }
}
