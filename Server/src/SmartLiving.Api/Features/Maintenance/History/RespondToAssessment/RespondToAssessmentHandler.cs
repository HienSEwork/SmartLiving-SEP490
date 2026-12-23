using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class RespondToAssessmentHandler(
    IMaintenanceAssessmentRepository assessmentRepository,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <summary>Agreeing closes the record (the share is then billed with the next monthly due); disputing returns it to the owner.</summary>
    /// <exception cref="BusinessException">
    /// NOT_FOUND when the resident cannot see the request or it has no assessment, NOT_ROOM_PAYER when the room head answers
    /// it, MSG02/MSG03 invalid answer or missing
    /// reason, INVALID_STATUS when nothing waits for the resident, COST_CHANGED when the amount differs from the one seen.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, ResidentCostAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.CanResidentSee(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        if (!MaintenanceRules.IsCostAnswererOf(scope, actor))
        {
            throw MaintenanceRules.NotCostAnswerer();
        }
        var assessment = await assessmentRepository.GetForRequestAsync(id, cancellationToken)
                         ?? throw BusinessException.NotFound("maintenance assessment");
        var entity = await workflow.GetRequestAsync(id, cancellationToken);
        if (assessment.ShareStatus != ResidentShareStatus.Awaiting || entity.Status != MaintenanceRequestStatus.Completed)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                "This cost no longer waits for your answer. Reload the request.");
        }
        var (agreed, note) = MaintenanceRules.ResidentAnswer(request.Decision, request.Note, request.ResidentShare,
            assessment.ResidentShare);

        var now = workflow.Now;
        assessment.Respond(agreed, note, now);
        var from = entity.Status;
        if (agreed)
        {
            entity.Close(now);
            // The share goes on the due of whoever heads the room now (who just agreed), not of an earlier head.
            assessment.ChargeTo(scope.PayerContractId);
        }
        var amount = MaintenanceRules.Money(assessment.ResidentShare);
        var summary = agreed ? $"Cư dân xác nhận chịu {amount}" : $"Cư dân phản đối khoản {amount}";
        // No running contract held by someone living in the room: no monthly due to add the share to.
        var collectDirectly = agreed && scope.PayerContractId is null;
        if (collectDirectly)
        {
            summary += $". {MaintenanceRules.CollectDirectlyNote}";
        }
        await workflow.AddEventAsync(entity, null,
            agreed ? MaintenanceEventAction.ResidentAgreed : MaintenanceEventAction.ResidentDisagreed, from,
            note is null ? summary : $"{summary}. {note}", actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the answer is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(scope.OwnerId, agreed ? "Cư dân xác nhận chi phí sửa chữa" : "Cư dân phản đối chi phí sửa chữa",
                (agreed, collectDirectly) switch
                {
                    (true, true) => $"{entity.RequestNo} - {entity.Title}: cư dân xác nhận chịu {amount}. Hồ sơ đã đóng. {MaintenanceRules.CollectDirectlyNote}.",
                    (true, false) => $"{entity.RequestNo} - {entity.Title}: cư dân xác nhận chịu {amount}. Hồ sơ đã đóng.",
                    _ => $"{entity.RequestNo} - {entity.Title}: cư dân phản đối khoản {amount}. Lý do: {note}",
                }),
        ], cancellationToken);

        return await details.GetAsync(actor, id, cancellationToken);
    }
}
