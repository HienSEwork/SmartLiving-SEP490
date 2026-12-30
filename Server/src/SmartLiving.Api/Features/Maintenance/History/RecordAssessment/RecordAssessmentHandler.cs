using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// UC-64. <see cref="CostParty"/>: Owner, Resident or Shared. <see cref="MaterialCost"/> and <see cref="LaborCost"/> are the
/// amounts the owner finalises; each defaults to the approved quote. A note is required when the result differs from the
/// approved quote. <see cref="ResidentShare"/> is required only for Shared.
/// </summary>
public sealed record RecordAssessmentRequest(
    string? CostParty, decimal? MaterialCost, decimal? LaborCost, decimal? ResidentShare, string? Note);

public sealed class RecordAssessmentHandler(
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceAssessmentRepository assessmentRepository,
    IMaintenanceQuoteRepository quoteRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <summary>
    /// One cost assessment per completed request (BR-37). It closes the record unless the resident's share is above what
    /// they agreed before the repair (BR-38): then the resident confirms first. After a dispute the owner may re-assess once.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid input (a note is required when the cost differs from the approved quote), INVALID_STATUS when not
    /// Completed, MSG04 when already assessed, REVISION_LIMIT when the disputed assessment was already revised once.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id,
        RecordAssessmentRequest request, CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var costParty = MaintenanceRules.CostPartyOf(request.CostParty);
        if (request.MaterialCost is < 0 or > QuoteService.MaxAmount)
        {
            throw MaintenanceRules.Invalid("materialCost");
        }
        if (request.LaborCost is < 0 or > QuoteService.MaxAmount)
        {
            throw MaintenanceRules.Invalid("laborCost");
        }
        var note = MaintenanceRules.Optional(request.Note, "note", 300);

        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Completed)
        {
            throw MaintenanceRules.InvalidStatus("assessed", entity.Status);
        }
        var existing = await assessmentRepository.GetForRequestAsync(id, cancellationToken);
        if (existing is not null && !existing.CanRevise)     // BR-37 one assessment; BR-38 one revision after a dispute
        {
            throw existing.ShareStatus == ResidentShareStatus.Disputed
                ? new BusinessException(ErrorKind.Conflict, "REVISION_LIMIT",
                    "The assessment was already revised once. Close the record without the resident's agreement.")
                : new BusinessException(ErrorKind.Conflict, "MSG04", MaintenanceRules.Msg04);
        }

        // BR-37: total = materials + labour approved by the owner, each defaulting to the approved quote of the completed
        // assignment (records completed before quotes existed may still carry the technician's own figures).
        var work = await CompletedWorkAsync(id, cancellationToken);
        var materialCost = request.MaterialCost ?? work.Approved?.MaterialCost ?? work.LegacyMaterial;
        var laborCost = request.LaborCost ?? work.Approved?.LaborCost ?? work.LegacyLabor;
        var total = materialCost + laborCost;
        if (work.Approved is { } quote && (materialCost != quote.MaterialCost || laborCost != quote.LaborCost) && note is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02",
                "A note is required when the final cost differs from the approved quote.", "note");
        }
        var residentShare = MaintenanceRules.ResidentPart(costParty, request.ResidentShare, total);
        // The resident has to read why before answering: paying more than the share set with the quote needs a reason.
        if (residentShare > (work.Approved?.ResidentShare ?? 0) && note is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02",
                "A note is required when the resident pays more than the share set when the quote was approved.", "note");
        }

        var payerChanged = MaintenanceRules.IsPayerChanged(scope, work.AgreedBy);
        var agreedShare = payerChanged ? 0 : work.AgreedShare;

        var now = workflow.Now;
        MaintenanceAssessment assessment;
        if (existing is null)
        {
            assessment = new MaintenanceAssessment(Guid.NewGuid(), id, costParty, materialCost, laborCost, residentShare, note,
                actor.UserId, now, agreedShare);
            await assessmentRepository.AddAsync(assessment, cancellationToken);
        }
        else
        {
            existing.Revise(costParty, materialCost, laborCost, residentShare, note, actor.UserId, now, agreedShare);
            assessment = existing;
        }
        assessment.ChargeTo(scope.PayerContractId);
        var from = entity.Status;
        var closes = assessment.IsSettledForClosing;
        if (closes)
        {
            entity.Close(now);
        }
        var summary = string.Create(MaintenanceRules.Vietnamese,
            $"{MaintenanceRules.CostPartyText(costParty)}: vật tư {materialCost:#,0.##} + công {laborCost:#,0.##} = tổng {total:#,0.##}, cư dân chịu {residentShare:#,0.##}");
        if (work.Approved is { } approved)
        {
            summary += string.Create(MaintenanceRules.Vietnamese, $" (báo giá đã duyệt {approved.TotalCost:#,0.##})");
        }
        // No running contract held by someone living in the room: no monthly due to add the share to.
        var collectDirectly = closes && residentShare > 0 && scope.PayerContractId is null;
        if (collectDirectly)
        {
            summary += $". {MaintenanceRules.CollectDirectlyNote}";
        }
        if (existing is not null)
        {
            summary = $"Đánh giá lại. {summary}";
        }
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Assessed, from, note is null ? summary : $"{summary}. {note}",
            actor.UserId, cancellationToken);
        if (!closes)
        {
            await workflow.AddEventAsync(entity, null, MaintenanceEventAction.ConsentRequested, entity.Status,
                payerChanged
                    ? $"Chờ cư dân xác nhận {MaintenanceRules.Money(residentShare)} (người đứng tên hợp đồng phòng đã thay đổi)"
                    : $"Chờ cư dân xác nhận {MaintenanceRules.Money(residentShare)} (đã đồng ý trước khi sửa: {MaintenanceRules.Money(agreedShare)})",
                actor.UserId, cancellationToken);
        }
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the assessment is committed; a failure is only logged. A confirmed share is added to the
        // resident's next monthly due (FE-23) unless the owner collects or waives it first.
        if (!closes)
        {
            await workflow.DeliverAsync(entity.Id,
            [
                new(scope.CostAnswererUserId, "Xác nhận chi phí sửa chữa",
                    $"{entity.RequestNo} - {entity.Title}: chủ nhà đề nghị bạn chịu {MaintenanceRules.Money(residentShare)} trên tổng " +
                    $"{MaintenanceRules.Money(total)}. Vui lòng xác nhận hoặc phản đối trong {MaintenanceAssessment.ConfirmWaitDays} ngày."),
            ], cancellationToken);
        }
        else if (existing is not null && residentShare == 0)
        {
            await workflow.DeliverAsync(entity.Id,
            [
                new(scope.CostAnswererUserId, "Chủ nhà chịu toàn bộ chi phí sửa chữa",
                    $"{entity.RequestNo} - {entity.Title}: sau khi xem ý kiến của bạn, chủ nhà chịu toàn bộ chi phí. Hồ sơ đã đóng."),
            ], cancellationToken);
        }
        else if (residentShare > 0)
        {
            await workflow.DeliverAsync(entity.Id,
            [
                new((collectDirectly ? work.AgreedBy : null) ?? scope.CostAnswererUserId, "Chi phí sửa chữa bạn chịu", collectDirectly
                    ? string.Create(MaintenanceRules.Vietnamese,
                        $"{entity.RequestNo} - {entity.Title}: bạn chịu {residentShare:#,0} đ trên tổng {total:#,0} đ. Phòng không có người đứng tên hợp đồng đang ở nên vui lòng trả trực tiếp cho chủ nhà.")
                    : string.Create(MaintenanceRules.Vietnamese,
                        $"{entity.RequestNo} - {entity.Title}: bạn chịu {residentShare:#,0} đ trên tổng {total:#,0} đ. Khoản này sẽ được cộng vào khoản thu tháng tới của bạn.")),
            ], cancellationToken);
        }

        return await details.GetAsync(actor, id, cancellationToken);
    }

    /// <summary>
    /// The latest approved quote of the completed assignment, what the resident agreed to pay before the repair (BR-38) and
    /// who agreed, and the amounts older records carry on the task.
    /// </summary>
    private async Task<(MaintenanceQuoteRow? Approved, decimal AgreedShare, Guid? AgreedBy, decimal LegacyMaterial, decimal LegacyLabor)> CompletedWorkAsync(
        Guid requestId, CancellationToken cancellationToken)
    {
        var completed = (await assignmentRepository.ListForRequestAsync(requestId, cancellationToken))
            .LastOrDefault(a => a.Status == AssignmentStatus.Completed);
        if (completed is null)
        {
            return (null, 0, null, 0, 0);
        }
        var approvedQuotes = (await quoteRepository.ListForRequestAsync(requestId, cancellationToken))
            .Where(q => q.AssignmentId == completed.Id && q.Status == QuoteStatus.Approved)
            .ToList();
        // The resident agreed to pay for a repair: when the technician could not repair, nothing counts as agreed.
        var agreed = completed.TaskProgress == TaskProgress.Failed
            ? 0
            : approvedQuotes.LastOrDefault(q => q.ResidentConsent == ResidentConsent.Agreed)?.ResidentShare ?? 0;
        var agreedBy = agreed > 0 ? await workflow.CostAgreedByAsync(requestId, completed.Id, cancellationToken) : null;
        return (approvedQuotes.LastOrDefault(), agreed, agreedBy, completed.MaterialCost ?? 0, completed.LaborCost ?? 0);
    }
}
