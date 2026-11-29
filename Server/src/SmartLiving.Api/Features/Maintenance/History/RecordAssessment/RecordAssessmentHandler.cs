using System.Globalization;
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
    /// <summary>One cost assessment per completed request (BR-37); recording it closes the record.</summary>
    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid input (a note is required when the cost differs from the approved quote), INVALID_STATUS when not
    /// Completed, MSG04 when already assessed.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id,
        RecordAssessmentRequest request, CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var costParty = MaintenanceRules.OneOf(request.CostParty, [CostParty.Owner, CostParty.Resident, CostParty.Shared], "costParty")
                        ?? throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("cost responsibility"), "costParty");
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
        if (await assessmentRepository.AnyAsync(a => a.RequestId == id, cancellationToken))     // BR-37
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", MaintenanceRules.Msg04);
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
        var residentShare = costParty switch
        {
            CostParty.Owner => 0m,
            CostParty.Resident => total,
            _ => SharedPart(request.ResidentShare, total),
        };

        var assessment = new MaintenanceAssessment(Guid.NewGuid(), id, costParty, materialCost, laborCost, residentShare, note,
            actor.UserId, workflow.Now);
        await assessmentRepository.AddAsync(assessment, cancellationToken);
        var from = entity.Status;
        entity.Close(workflow.Now);
        var summary = string.Create(MaintenanceRules.Vietnamese,
            $"{MaintenanceRules.CostPartyText(costParty)}: vật tư {materialCost:#,0.##} + công {laborCost:#,0.##} = tổng {total:#,0.##}, cư dân chịu {residentShare:#,0.##}");
        if (work.Approved is { } approved)
        {
            summary += string.Create(MaintenanceRules.Vietnamese, $" (báo giá đã duyệt {approved.TotalCost:#,0.##})");
        }
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Assessed, from, note is null ? summary : $"{summary}. {note}",
            actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the assessment is committed; a failure is only logged. The share is added to the
        // resident's next monthly due (FE-23) unless the owner collects or waives it first.
        if (residentShare > 0)
        {
            await workflow.DeliverAsync(entity.Id,
            [
                new(scope.ResidentUserId, "Chi phí sửa chữa bạn chịu", string.Create(MaintenanceRules.Vietnamese,
                    $"{entity.RequestNo} - {entity.Title}: bạn chịu {residentShare:#,0} đ trên tổng {total:#,0} đ. Khoản này sẽ được cộng vào khoản thu tháng tới của bạn.")),
            ], cancellationToken);
        }

        return await details.GetAsync(actor, id, cancellationToken);
    }

    /// <summary>The latest approved quote of the completed assignment and the amounts older records carry on the task.</summary>
    private async Task<(MaintenanceQuoteRow? Approved, decimal LegacyMaterial, decimal LegacyLabor)> CompletedWorkAsync(
        Guid requestId, CancellationToken cancellationToken)
    {
        var completed = (await assignmentRepository.ListForRequestAsync(requestId, cancellationToken))
            .LastOrDefault(a => a.Status == AssignmentStatus.Completed);
        if (completed is null)
        {
            return (null, 0, 0);
        }
        var approved = (await quoteRepository.ListForRequestAsync(requestId, cancellationToken))
            .LastOrDefault(q => q.AssignmentId == completed.Id && q.Status == QuoteStatus.Approved);
        return (approved, completed.MaterialCost ?? 0, completed.LaborCost ?? 0);
    }

    /// <summary>Shared cost: the resident pays part of a non-zero total, never all of it.</summary>
    private static decimal SharedPart(decimal? residentShare, decimal total)
    {
        if (residentShare is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("resident share"), "residentShare");
        }
        if (total <= 0)
        {
            throw MaintenanceRules.Invalid("laborCost");
        }
        return residentShare is > 0 && residentShare < total ? residentShare.Value : throw MaintenanceRules.Invalid("residentShare");
    }
}
