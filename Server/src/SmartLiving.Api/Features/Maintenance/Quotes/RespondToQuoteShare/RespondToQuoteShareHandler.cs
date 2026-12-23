using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// BR-38 answer of the resident. <see cref="Decision"/>: <c>Agree</c> or <c>Disagree</c> (a <see cref="Note"/> is required);
/// <see cref="ResidentShare"/> = the amount the resident saw, so a change made meanwhile by the owner is not agreed blindly.
/// </summary>
public sealed record ResidentCostAnswerRequest(string? Decision, string? Note, decimal? ResidentShare);

public sealed class RespondToQuoteShareHandler(
    IMaintenanceQuoteRepository quoteRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianRepository technicianRepository,
    QuoteService quotes,
    MaintenanceWorkflowService workflow,
    MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">
    /// NOT_FOUND when the quote is not about a request the resident can see, NOT_ROOM_PAYER when the room head answers it
    /// (the reporter is a roommate), MSG02/MSG03 invalid answer or missing reason,
    /// INVALID_STATUS when nothing waits for the resident (already answered, decided by the owner, assignment ended),
    /// COST_CHANGED when the amount differs from the one the resident saw.
    /// </exception>
    public async Task<MaintenanceRequestDetailResponse> HandleAsync(Actor actor, Guid quoteId, ResidentCostAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var quote = await quoteRepository.GetByIdAsync(quoteId, cancellationToken) ?? throw BusinessException.NotFound("quote");
        var scope = await workflow.GetScopeAsync(quote.RequestId, cancellationToken);
        if (!MaintenanceRules.CanResidentSee(scope, actor) || quote.ResidentConsent == ResidentConsent.NotNeeded)
        {
            throw BusinessException.NotFound("quote");
        }
        if (!MaintenanceRules.IsCostAnswererOf(scope, actor))
        {
            throw MaintenanceRules.NotCostAnswerer();
        }
        var assignment = await assignmentRepository.GetByIdAsync(quote.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        if (quote.Status != QuoteStatus.Approved || quote.ResidentConsent != ResidentConsent.Pending
            || assignment.Status != AssignmentStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                "This cost no longer waits for your answer. Reload the request.");
        }
        var (agreed, note) = MaintenanceRules.ResidentAnswer(request.Decision, request.Note, request.ResidentShare,
            quote.ResidentShare ?? 0);

        await quotes.EnsureLatestApprovedAsync(quote, cancellationToken);
        var entity = await workflow.GetRequestAsync(quote.RequestId, cancellationToken);
        quote.Respond(agreed, note, workflow.Now);
        var amount = MaintenanceRules.Money(quote.ResidentShare ?? 0);
        var summary = agreed ? $"Cư dân đồng ý chịu {amount}" : $"Cư dân không đồng ý chịu {amount}";
        await workflow.AddEventAsync(entity, assignment.Id,
            agreed ? MaintenanceEventAction.ResidentAgreed : MaintenanceEventAction.ResidentDisagreed, entity.Status,
            note is null ? summary : $"{summary}. {note}", actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the answer is committed; a failure is only logged.
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);
        List<MaintenanceNotice> notices =
        [
            new(scope.OwnerId, agreed ? "Cư dân đồng ý chi phí sửa chữa" : "Cư dân không đồng ý chi phí sửa chữa",
                agreed
                    ? $"{entity.RequestNo} - {entity.Title}: cư dân đồng ý chịu {amount}. Hãy hẹn ngày sửa nếu kỹ thuật viên chưa sửa ngay."
                    : $"{entity.RequestNo} - {entity.Title}: cư dân không đồng ý chịu {amount}. Lý do: {note}"),
        ];
        if (agreed)
        {
            notices.Add(new(technician?.UserId, "Có thể bắt đầu sửa",
                $"{entity.RequestNo} - {entity.Title}: cư dân đã đồng ý phần chi phí của báo giá."));
        }
        await workflow.DeliverAsync(entity.Id, notices, cancellationToken);

        return await details.GetAsync(actor, entity.Id, cancellationToken);
    }
}
