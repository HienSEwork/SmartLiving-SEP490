using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary><see cref="Note"/>: optional explanation kept on the timeline.</summary>
public sealed record CloseUnagreedAssessmentRequest(string? Note);

public sealed class CloseUnagreedAssessmentHandler(
    IMaintenanceAssessmentRepository assessmentRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope or without an assessment, TOO_EARLY while the resident may still answer,
    /// INVALID_STATUS when nothing waits for the resident.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, CloseUnagreedAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var note = MaintenanceRules.Optional(request.Note, "note", 300);
        var assessment = await assessmentRepository.GetForRequestAsync(id, cancellationToken)
                         ?? throw BusinessException.NotFound("maintenance assessment");
        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (!ResidentShareStatus.IsOpen(assessment.ShareStatus) || entity.Status != MaintenanceRequestStatus.Completed)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                $"The record cannot be closed this way while the resident share is {assessment.ShareStatus}.");
        }
        var now = workflow.Now;
        if (!assessment.CanOwnerClose(now))
        {
            throw new BusinessException(ErrorKind.Conflict, "TOO_EARLY",
                $"The resident still has {MaintenanceAssessment.ConfirmWaitDays} days to answer.");
        }

        var reason = assessment.ShareStatus == ResidentShareStatus.Disputed ? "cư dân phản đối" : "cư dân chưa phản hồi";
        assessment.CloseUnagreed(now);
        var from = entity.Status;
        entity.Close(now);
        var amount = MaintenanceRules.Money(assessment.ResidentShare);
        var summary = $"Đóng hồ sơ khi {reason}: khoản {amount} không tự cộng vào khoản thu";
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.OwnerDecided, from,
            note is null ? summary : $"{summary}. {note}", actor.UserId, cancellationToken);
        await workflow.AuditAsync(MaintenanceAuditAction.CostOwnerDecided, entity, actor.UserId,
            $"{entity.RequestNo}: {summary}", cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the record is closed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(scope.CostAnswererUserId, "Chủ nhà đã đóng hồ sơ sửa chữa",
                $"{entity.RequestNo} - {entity.Title}: hồ sơ đã đóng. Khoản {amount} chưa được bạn đồng ý nên không tự cộng vào khoản thu; " +
                "chủ nhà sẽ trao đổi trực tiếp với bạn."),
        ], cancellationToken);

        return await details.GetAsync(actor, id, cancellationToken);
    }
}
