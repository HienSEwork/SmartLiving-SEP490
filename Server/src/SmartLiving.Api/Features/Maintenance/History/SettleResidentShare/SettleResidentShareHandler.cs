using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary><see cref="Outcome"/>: <c>Collected</c> or <c>Waived</c>; waiving needs a <see cref="Note"/>.</summary>
public sealed record SettleResidentShareRequest(string? Outcome, string? Note);

public sealed class SettleResidentShareHandler(
    IMaintenanceAssessmentRepository assessmentRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope or when the request has no assessment, MSG02/MSG03 invalid outcome or missing
    /// reason when waiving, INVALID_STATUS when the resident owes nothing or the share was already settled.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, SettleResidentShareRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var outcome = MaintenanceRules.OneOf(request.Outcome, [ResidentShareStatus.Collected, ResidentShareStatus.Waived], "outcome")
                      ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("outcome"), "outcome");
        var collected = outcome == ResidentShareStatus.Collected;
        var note = MaintenanceRules.Optional(request.Note, "note", 300);
        if (!collected && note is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("reason"), "note");
        }

        var assessment = await assessmentRepository.GetForRequestAsync(id, cancellationToken)
                         ?? throw BusinessException.NotFound("maintenance assessment");
        if (assessment.ShareStatus is not (ResidentShareStatus.Pending or ResidentShareStatus.Unagreed))
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                $"The resident share cannot be settled while it is {assessment.ShareStatus}.");
        }

        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        // Whoever agreed owes the share, also after moving out; a share nobody agreed to is settled with the one who was asked.
        var debtor = (assessment.ShareStatus == ResidentShareStatus.Pending
            ? await workflow.CostAgreedByAsync(id, null, cancellationToken) : null) ?? scope.CostAnswererUserId;
        assessment.SettleShare(collected, note, actor.UserId, workflow.Now);
        var amount = string.Create(MaintenanceRules.Vietnamese, $"{assessment.ResidentShare:#,0} đ");
        var summary = collected ? $"Đã thu {amount} cư dân chịu" : $"Miễn {amount} cư dân chịu";
        await workflow.AddEventAsync(entity, null,
            collected ? MaintenanceEventAction.ShareCollected : MaintenanceEventAction.ShareWaived, entity.Status,
            note is null ? summary : $"{summary}. {note}", actor.UserId, cancellationToken);
        await workflow.AuditAsync(collected ? MaintenanceAuditAction.ShareCollected : MaintenanceAuditAction.ShareWaived, entity,
            actor.UserId, $"{entity.RequestNo}: {summary}{(note is null ? "" : $". {note}")}", cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the settlement is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(debtor, collected ? "Chủ nhà đã xác nhận thu tiền sửa chữa" : "Chủ nhà miễn tiền sửa chữa",
                $"{entity.RequestNo} - {entity.Title}: {(collected ? $"đã nhận {amount}" : $"bạn không phải trả {amount}")}{(note is null ? "" : $". {note}")}"),
        ], cancellationToken);

        return await details.GetAsync(actor, id, cancellationToken);
    }
}
