using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// <see cref="Action"/>: <c>Revise</c> (new <see cref="CostParty"/> / <see cref="ResidentShare"/>, asked to the resident again;
/// once, after a refusal) or <c>Proceed</c> (the repair goes ahead without the resident's agreement, after a refusal or
/// <see cref="MaintenanceQuote.ConsentWaitDays"/> days without an answer; nothing is billed automatically then).
/// </summary>
public sealed record ResolveQuoteShareRequest(string? Action, string? CostParty, decimal? ResidentShare, string? Note);

public sealed class ResolveQuoteShareHandler(
    IMaintenanceQuoteRepository quoteRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianRepository technicianRepository,
    QuoteService quotes,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    private const string Revise = "Revise";
    private const string Proceed = "Proceed";

    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's scope, MSG02/MSG03 invalid action or split, REVISION_LIMIT when the split was already
    /// revised once, TOO_EARLY while the resident may still answer, INVALID_STATUS when nothing waits for the owner.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid quoteId, ResolveQuoteShareRequest request,
        CancellationToken cancellationToken)
    {
        var quote = await quoteRepository.GetByIdAsync(quoteId, cancellationToken) ?? throw BusinessException.NotFound("quote");
        var scope = await workflow.GetScopeAsync(quote.RequestId, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("quote");
        }
        var action = MaintenanceRules.OneOf(request.Action, [Revise, Proceed], "action")
                     ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("action"), "action");
        var note = MaintenanceRules.Optional(request.Note, "note", 300);
        var assignment = await assignmentRepository.GetByIdAsync(quote.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        if (quote.Status != QuoteStatus.Approved || !ResidentConsent.BlocksWork(quote.ResidentConsent)
            || assignment.Status != AssignmentStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                $"The cost share cannot be changed while the resident's answer is {quote.ResidentConsent}.");
        }

        var now = workflow.Now;
        await quotes.EnsureLatestApprovedAsync(quote, cancellationToken);
        var entity = await workflow.GetRequestAsync(quote.RequestId, cancellationToken);
        var total = MaintenanceRules.Money(quote.TotalCost);
        string title, content;
        Guid? notify;
        var extra = new List<MaintenanceNotice>();
        if (action == Revise)
        {
            var costParty = MaintenanceRules.CostPartyOf(request.CostParty);
            var residentShare = MaintenanceRules.ResidentPart(costParty, request.ResidentShare, quote.TotalCost);
            if (quote.ResidentConsent != ResidentConsent.Disagreed)
            {
                throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS", "The resident has not answered yet.");
            }
            if (!quote.CanRevise)
            {
                throw new BusinessException(ErrorKind.Conflict, "REVISION_LIMIT",
                    "The cost share was already revised once. Bear the cost or let the repair go ahead.");
            }
            quote.ReviseCostShare(costParty, residentShare, now);
            var share = $"{MaintenanceRules.CostPartyText(costParty)}: cư dân chịu {MaintenanceRules.Money(residentShare)} trên tổng {total}";
            await workflow.AddEventAsync(entity, assignment.Id,
                residentShare > 0 ? MaintenanceEventAction.ConsentRequested : MaintenanceEventAction.OwnerDecided, entity.Status,
                note is null ? $"Điều chỉnh: {share}" : $"Điều chỉnh: {share}. {note}", actor.UserId, cancellationToken);
            notify = scope.CostAnswererUserId;
            title = residentShare > 0 ? "Chủ nhà điều chỉnh chi phí sửa chữa" : "Chủ nhà chịu toàn bộ chi phí sửa chữa";
            content = residentShare > 0
                ? $"{entity.RequestNo} - {entity.Title}: phần bạn chịu đổi thành {MaintenanceRules.Money(residentShare)}. Vui lòng xác nhận lại."
                : $"{entity.RequestNo} - {entity.Title}: bạn không phải trả chi phí sửa chữa này.";
            if (residentShare <= 0)
            {
                var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);
                extra.Add(new(technician?.UserId, "Có thể bắt đầu sửa",
                    $"{entity.RequestNo} - {entity.Title}: chủ nhà cho phép bắt đầu sửa."));
            }
        }
        else
        {
            if (!quote.CanOwnerDecide(now))
            {
                throw new BusinessException(ErrorKind.Conflict, "TOO_EARLY",
                    $"The resident still has {MaintenanceQuote.ConsentWaitDays} days to answer.");
            }
            var unanswered = quote.ResidentConsent == ResidentConsent.Pending;
            quote.OwnerDecides(now);
            var reason = unanswered ? "cư dân chưa phản hồi" : "cư dân không đồng ý";
            await workflow.AddEventAsync(entity, assignment.Id, MaintenanceEventAction.OwnerDecided, entity.Status,
                note is null ? $"Chủ nhà cho sửa tiếp ({reason})" : $"Chủ nhà cho sửa tiếp ({reason}). {note}", actor.UserId,
                cancellationToken);
            await workflow.AuditAsync(MaintenanceAuditAction.CostOwnerDecided, entity, actor.UserId,
                $"{entity.RequestNo}: sửa tiếp khi {reason}", cancellationToken);
            var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);
            notify = technician?.UserId;
            title = "Có thể bắt đầu sửa";
            content = $"{entity.RequestNo} - {entity.Title}: chủ nhà cho phép bắt đầu sửa.";
        }
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the change is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id, [new(notify, title, content), .. extra], cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
