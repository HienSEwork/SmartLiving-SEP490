using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-64. <see cref="CostParty"/>: Owner, Resident or Shared. <see cref="ResidentShare"/> is required only for Shared.</summary>
public sealed record RecordAssessmentRequest(string? CostParty, decimal? Amount, decimal? ResidentShare, string? Note);

public sealed class RecordAssessmentHandler(
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceAssessmentRepository assessmentRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    private const decimal MaxAmount = 1_000_000_000_000m;

    /// <summary>One cost assessment per completed request (BR-37); recording it closes the record.</summary>
    /// <exception cref="BusinessException">MSG02/MSG03 invalid input, INVALID_STATUS when not Completed, MSG04 when already assessed.</exception>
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
        if (request.Amount is < 0 or > MaxAmount)
        {
            throw MaintenanceRules.Invalid("amount");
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

        // Without an amount, the cost reported by the technician of the completed assignment is used.
        var total = request.Amount ?? await ReportedCostAsync(id, cancellationToken);
        var residentShare = costParty switch
        {
            CostParty.Owner => 0m,
            CostParty.Resident => total,
            _ => SharedPart(request.ResidentShare, total),
        };

        var assessment = new MaintenanceAssessment(Guid.NewGuid(), id, costParty, total, residentShare, note, actor.UserId, workflow.Now);
        await assessmentRepository.AddAsync(assessment, cancellationToken);
        var from = entity.Status;
        entity.Close(workflow.Now);
        var summary = string.Create(CultureInfo.InvariantCulture,
            $"{costParty}: tổng {total:0.##}, cư dân chịu {residentShare:0.##}");
        await workflow.AddEventAsync(entity, null, MaintenanceEventAction.Assessed, from, note is null ? summary : $"{summary}. {note}",
            actor.UserId, cancellationToken);
        if (residentShare > 0)
        {
            await workflow.NotifyAsync(scope.ResidentUserId, "Chi phí sửa chữa",
                string.Create(CultureInfo.InvariantCulture,
                    $"{entity.RequestNo} - {entity.Title}: bạn chịu {residentShare:#,0} đ, sẽ được cộng vào kỳ thanh toán."),
                entity.Id, cancellationToken);
        }
        await workflow.SaveAsync(cancellationToken);

        return await details.GetAsync(actor, id, cancellationToken);
    }

    private async Task<decimal> ReportedCostAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var completed = (await assignmentRepository.ListForRequestAsync(requestId, cancellationToken))
            .LastOrDefault(a => a.Status == AssignmentStatus.Completed);
        return (completed?.MaterialCost ?? 0) + (completed?.LaborCost ?? 0);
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
            throw MaintenanceRules.Invalid("amount");
        }
        return residentShare is > 0 && residentShare < total ? residentShare.Value : throw MaintenanceRules.Invalid("residentShare");
    }
}
