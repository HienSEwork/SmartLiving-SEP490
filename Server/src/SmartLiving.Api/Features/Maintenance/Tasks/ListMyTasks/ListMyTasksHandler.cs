using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-55 filter. <see cref="Status"/> is a task progress value.</summary>
public sealed record MaintenanceTaskQuery(string? Status, string? Priority);

public sealed class ListMyTasksHandler(
    IMaintenanceTaskRepository taskRepository, IMaintenanceQuoteRepository quoteRepository, TaskAccessService tasks,
    MaintenanceWorkflowService workflow, IMapper mapper)
{
    /// <summary>How long a finished task stays in "my tasks".</summary>
    public static readonly TimeSpan RecentlyFinished = TimeSpan.FromDays(30);

    public async Task<IReadOnlyList<MaintenanceTaskSummaryResponse>> HandleAsync(Actor actor,
        MaintenanceTaskQuery query, CancellationToken cancellationToken)
    {
        var progress = MaintenanceRules.OneOf(query.Status, TaskProgress.All, "status");
        var priority = MaintenanceRules.OneOf(query.Priority, MaintenancePriority.All, "priority");
        var technician = await tasks.GetMyProfileAsync(actor, cancellationToken);

        var rows = await taskRepository.ListForTechnicianAsync(technician.Id, workflow.Now - RecentlyFinished, cancellationToken);
        var filtered = rows
            .Where(r => (progress is null || r.Progress == progress) && (priority is null || r.Priority == priority))
            .OrderBy(r => TaskProgress.IsFinished(r.Progress))                 // open tasks first
            .ThenBy(r => MaintenancePriority.Rank(r.Priority))
            .ThenBy(r => r.ScheduledAt ?? r.AssignedAt)
            .ToList();

        // Tasks whose quote waits for the owner: the technician cannot start the repair yet.
        var assignmentIds = filtered.Select(r => r.AssignmentId).ToList();
        var quotes = await quoteRepository.FindAsync(q => assignmentIds.Contains(q.AssignmentId)
            && (q.Status == QuoteStatus.Pending || q.Status == QuoteStatus.Approved), cancellationToken);
        var waiting = quotes.Where(q => q.Status == QuoteStatus.Pending).Select(q => q.AssignmentId).ToHashSet();
        // BR-38: the latest approved quote still waits for the resident (or was refused): the work is blocked too.
        var resident = quotes.Where(q => q.Status == QuoteStatus.Approved)
            .GroupBy(q => q.AssignmentId)
            .Where(g => ResidentConsent.BlocksWork(g.OrderByDescending(q => q.DecidedAt).First().ResidentConsent))
            .Select(g => g.Key)
            .ToHashSet();
        return mapper.Map<List<MaintenanceTaskSummaryResponse>>(filtered)
            .Select(s => s with { HasPendingQuote = waiting.Contains(s.AssignmentId), AwaitingResident = resident.Contains(s.AssignmentId) })
            .ToList();
    }
}
