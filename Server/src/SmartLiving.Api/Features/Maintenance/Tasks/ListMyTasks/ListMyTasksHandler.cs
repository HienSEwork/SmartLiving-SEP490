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
        var waiting = (await quoteRepository.FindAsync(q => assignmentIds.Contains(q.AssignmentId) && q.Status == QuoteStatus.Pending,
            cancellationToken)).Select(q => q.AssignmentId).ToHashSet();
        return mapper.Map<List<MaintenanceTaskSummaryResponse>>(filtered)
            .Select(s => waiting.Contains(s.AssignmentId) ? s with { HasPendingQuote = true } : s)
            .ToList();
    }
}
