using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// UC-52/53 extension. <see cref="Decision"/>: <c>Approve</c> or <c>Reject</c>; rejecting needs a <see cref="Note"/>.
/// Approving says who pays (BR-38): <see cref="CostParty"/> Owner (default), Resident or Shared with
/// <see cref="ResidentShare"/>. A resident share waits for the resident's agreement unless <see cref="ProceedNow"/>
/// (urgent work: repair first, the resident confirms the cost afterwards).
/// </summary>
public sealed record DecideQuoteRequest(string? Decision, string? Note, string? CostParty = null, decimal? ResidentShare = null,
    bool ProceedNow = false);

public sealed class DecideQuoteHandler(
    IMaintenanceQuoteRepository quoteRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianRepository technicianRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    private const string Approve = "Approve";
    private const string Reject = "Reject";

    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope, MSG02/MSG03 invalid decision, cost split or missing reason when rejecting,
    /// INVALID_STATUS when the quote was already decided, has lapsed or its task has ended.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid quoteId, DecideQuoteRequest request,
        CancellationToken cancellationToken)
    {
        var quote = await quoteRepository.GetByIdAsync(quoteId, cancellationToken) ?? throw BusinessException.NotFound("quote");
        var scope = await workflow.GetScopeAsync(quote.RequestId, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("quote");
        }
        var decision = MaintenanceRules.OneOf(request.Decision, [Approve, Reject], "decision")
                       ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("decision"), "decision");
        var approved = decision == Approve;
        var note = MaintenanceRules.Optional(request.Note, "note", 300);
        if (!approved && note is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("reason"), "note");
        }
        var costParty = approved && request.CostParty is not null ? MaintenanceRules.CostPartyOf(request.CostParty) : CostParty.Owner;
        var residentShare = approved ? MaintenanceRules.ResidentPart(costParty, request.ResidentShare, quote.TotalCost) : 0m;
        if (!quote.IsPending)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS", $"The quote cannot be decided while it is {quote.Status}.");
        }

        var entity = await workflow.GetRequestAsync(quote.RequestId, cancellationToken);
        var assignment = await assignmentRepository.GetByIdAsync(quote.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        if (assignment.Status != AssignmentStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS", "The quote cannot be decided because its task has ended.");
        }
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);

        var now = workflow.Now;
        quote.Decide(approved, note, actor.UserId, now);
        if (approved)
        {
            quote.SetCostShare(costParty, residentShare, request.ProceedNow, now);
        }
        var total = MaintenanceRules.Money(quote.TotalCost);
        await workflow.AddEventAsync(entity, assignment.Id,
            approved ? MaintenanceEventAction.QuoteApproved : MaintenanceEventAction.QuoteRejected, entity.Status,
            note is null ? $"Báo giá {total}" : $"Báo giá {total}. {note}", actor.UserId, cancellationToken);
        var share = $"{MaintenanceRules.CostPartyText(costParty)}: cư dân chịu {MaintenanceRules.Money(residentShare)} trên tổng {total}";
        if (approved && quote.ResidentConsent == ResidentConsent.Pending)
        {
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.ConsentRequested, entity.Status,
                share, actor.UserId, cancellationToken);
        }
        else if (approved && quote.ResidentConsent == ResidentConsent.OwnerDecided)
        {
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.OwnerDecided, entity.Status,
                $"Sửa trước, cư dân xác nhận chi phí sau. {share}", actor.UserId, cancellationToken);
            await workflow.AuditAsync(MaintenanceAuditAction.CostOwnerDecided, entity, actor.UserId,
                $"{entity.RequestNo}: sửa trước khi cư dân đồng ý. {share}", cancellationToken);
        }
        await workflow.AuditAsync(approved ? MaintenanceAuditAction.QuoteApproved : MaintenanceAuditAction.QuoteRejected, entity,
            actor.UserId, $"{entity.RequestNo}: {total}{(note is null ? "" : $". {note}")}", cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the decision is committed; a failure is only logged.
        var waiting = approved && quote.ResidentConsent == ResidentConsent.Pending;
        List<MaintenanceNotice> notices =
        [
            new(technician?.UserId,
                !approved ? "Báo giá bị từ chối" : waiting ? "Báo giá đã duyệt, chờ cư dân đồng ý" : "Báo giá đã được duyệt",
                waiting
                    ? $"{entity.RequestNo} - {entity.Title}: {total}. Chưa bắt đầu sửa cho đến khi cư dân đồng ý phần chi phí."
                    : $"{entity.RequestNo} - {entity.Title}: {total}{(note is null ? "" : $". {note}")}"),
        ];
        if (waiting)
        {
            notices.Add(new(scope.CostAnswererUserId, "Xác nhận chi phí sửa chữa",
                $"{entity.RequestNo} - {entity.Title}: bạn được đề nghị chịu {MaintenanceRules.Money(residentShare)} trên tổng {total}. " +
                $"Vui lòng đồng ý hoặc không đồng ý trong {MaintenanceQuote.ConsentWaitDays} ngày."));
        }
        await workflow.DeliverAsync(entity.Id, notices, cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
