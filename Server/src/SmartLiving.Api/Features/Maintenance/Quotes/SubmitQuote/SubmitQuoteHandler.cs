using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-58 extension. A quote is materials + labour (VND); the total must be above zero.</summary>
public sealed record SubmitQuoteRequest(decimal? MaterialCost, decimal? LaborCost, string? Note);

public sealed class SubmitQuoteHandler(
    TaskAccessService tasks, IMaintenanceQuoteRepository quoteRepository, MaintenanceWorkflowService workflow)
{
    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid input, TASK_NOT_ASSIGNED_TO_YOU, TASK_CLOSED, TASK_NOT_ACCEPTED (accept the task first),
    /// QUOTE_PENDING when the owner has not decided the previous quote.
    /// </exception>
    public async Task<MaintenanceTaskDetailResponse> HandleAsync(Actor actor, Guid taskId, SubmitQuoteRequest request,
        CancellationToken cancellationToken)
    {
        var materialCost = QuoteService.Amount(request.MaterialCost, "materialCost");
        var laborCost = QuoteService.Amount(request.LaborCost, "laborCost");
        if (materialCost + laborCost <= 0)
        {
            throw MaintenanceRules.Invalid("laborCost");
        }
        var note = MaintenanceRules.Required(request.Note, "note", "note", 500);

        var row = await tasks.GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await tasks.LoadOpenTaskAsync(row, cancellationToken);
        TaskAccessService.EnsureAccepted(task, "quoted");
        if (await quoteRepository.AnyAsync(q => q.AssignmentId == row.AssignmentId && q.Status == QuoteStatus.Pending, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "QUOTE_PENDING",
                "Your previous quote is still waiting for the owner. Wait for the decision first.");
        }
        var scope = await workflow.GetScopeAsync(entity.Id, cancellationToken);

        var quote = new MaintenanceQuote(Guid.NewGuid(), row.AssignmentId, entity.Id, materialCost, laborCost, note, actor.UserId,
            workflow.Now);
        await quoteRepository.AddAsync(quote, cancellationToken);
        var summary = string.Create(CultureInfo.InvariantCulture,
            $"Báo giá: vật tư {materialCost:#,0} + công {laborCost:#,0} = {quote.TotalCost:#,0} đ");
        var overLimit = row.CostLimit is { } limit && quote.TotalCost > limit;
        await workflow.AddEventAsync(entity, row.AssignmentId, MaintenanceEventAction.QuoteSubmitted, entity.Status,
            $"{summary}{(overLimit ? " (vượt hạn mức)" : "")}. {note}", actor.UserId, cancellationToken);
        await workflow.SaveAsync(cancellationToken);

        // CR12: notify only once the quote is committed; a failure is only logged.
        await workflow.DeliverAsync(entity.Id,
        [
            new(scope.OwnerId, "Báo giá mới cần duyệt",
                string.Create(CultureInfo.InvariantCulture,
                    $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: {quote.TotalCost:#,0} đ{(overLimit ? " (vượt hạn mức)" : "")}.")),
        ], cancellationToken);

        return await tasks.ReloadAsync(taskId, cancellationToken);
    }
}
