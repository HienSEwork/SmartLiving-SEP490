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
    /// NOT_FOUND when the request is not the resident's own or has no assessment, MSG02/MSG03 invalid answer or missing
    /// reason, INVALID_STATUS when nothing waits for the resident, COST_CHANGED when the amount differs from the one seen.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid id, ResidentCostAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await workflow.GetScopeAsync(id, cancellationToken);
        if (!MaintenanceRules.IsResidentOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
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
        }
        var amount = MaintenanceRules.Money(assessment.ResidentShare);
        var summary = agreed ? $"Cư dân xác nhận chịu {amount}" : $"Cư dân phản đối khoản {amount}";
        await workflow.AddEventAsync(entity, null,
            agreed ? MaintenanceEventAction.ResidentAgreed : MaintenanceEventAction.ResidentDisagreed, from,
            note is null ? summary : $"{summary}. {note}", actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the answer is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(scope.OwnerId, agreed ? "Cư dân xác nhận chi phí sửa chữa" : "Cư dân phản đối chi phí sửa chữa",
                agreed
                    ? $"{entity.RequestNo} - {entity.Title}: cư dân xác nhận chịu {amount}. Hồ sơ đã đóng."
                    : $"{entity.RequestNo} - {entity.Title}: cư dân phản đối khoản {amount}. Lý do: {note}"),
        ], cancellationToken);

        return await details.GetAsync(actor, id, cancellationToken);
    }
}
