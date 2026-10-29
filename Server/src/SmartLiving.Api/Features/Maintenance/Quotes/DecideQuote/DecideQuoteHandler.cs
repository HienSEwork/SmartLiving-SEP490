using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-52/53 extension. <see cref="Decision"/>: <c>Approve</c> or <c>Reject</c>; rejecting needs a <see cref="Note"/>.</summary>
public sealed record DecideQuoteRequest(string? Decision, string? Note);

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
    /// NOT_FOUND outside the owner's scope, MSG02/MSG03 invalid decision or missing reason when rejecting,
    /// INVALID_STATUS when the quote was already decided or has lapsed.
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
        if (!quote.IsPending)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS", $"The quote cannot be decided while it is {quote.Status}.");
        }

        var entity = await workflow.GetRequestAsync(quote.RequestId, cancellationToken);
        var assignment = await assignmentRepository.GetByIdAsync(quote.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);

        quote.Decide(approved, note, actor.UserId, workflow.Now);
        var total = string.Create(CultureInfo.InvariantCulture, $"{quote.TotalCost:#,0} đ");
        await workflow.AddEventAsync(entity, assignment.Id,
            approved ? MaintenanceEventAction.QuoteApproved : MaintenanceEventAction.QuoteRejected, entity.Status,
            note is null ? $"Báo giá {total}" : $"Báo giá {total}. {note}", actor.UserId, cancellationToken);
        await workflow.AuditAsync(approved ? MaintenanceAuditAction.QuoteApproved : MaintenanceAuditAction.QuoteRejected, entity,
            actor.UserId, $"{entity.RequestNo}: {total}{(note is null ? "" : $". {note}")}", cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the decision is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(technician?.UserId, approved ? "Báo giá đã được duyệt" : "Báo giá bị từ chối",
                $"{entity.RequestNo} - {entity.Title}: {total}{(note is null ? "" : $". {note}")}"),
        ], cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
