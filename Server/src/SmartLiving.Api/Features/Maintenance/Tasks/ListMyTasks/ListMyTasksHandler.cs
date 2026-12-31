using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-55 filter. <see cref="Status"/> is a task progress value.</summary>
public sealed record MaintenanceTaskQuery(string? Status, string? Priority);

public sealed class ListMyTasksHandler(
    IMaintenanceTaskRepository taskRepository, IMaintenanceQuoteRepository quoteRepository, TaskAccessService tasks,
    TechnicianScheduleService schedule, MaintenanceWorkflowService workflow, IMapper mapper)
{
    /// <summary>How long a finished task stays in "my tasks".</summary>
    public static readonly TimeSpan RecentlyFinished = TimeSpan.FromDays(30);

    public async Task<IReadOnlyList<MaintenanceTaskSummaryResponse>> HandleAsync(Actor actor,
        MaintenanceTaskQuery query, CancellationToken cancellationToken)
    {
        var progress = MaintenanceRules.OneOf(query.Status, TaskProgress.All, "status");
        var priority = MaintenanceRules.OneOf(query.Priority, MaintenancePriority.Choices, "priority");
        // One login can be in the rosters of several owners: the list holds the tasks of all of them.
        var mine = await tasks.GetMyTechnicianIdsAsync(actor, cancellationToken);
        if (mine.Count == 0)
        {
            return [];
        }

        var rows = await taskRepository.ListForTechnicianAsync(mine, workflow.Now - RecentlyFinished, cancellationToken);
        var filtered = rows
            .Where(r => (progress is null || r.Progress == progress) && (priority is null || MaintenancePriority.Same(r.Priority, priority)))
            .OrderBy(r => TaskProgress.IsFinished(r.Progress))                 // open tasks first
            .ThenBy(r => MaintenancePriority.Rank(r.Priority))
            .ThenBy(r => r.ScheduledAt ?? r.AssignedAt)
            .ToList();

        // Tasks whose quote waits for the owner: the technician cannot start the repair yet.
        var assignmentIds = filtered.Select(r => r.AssignmentId).ToList();
        var quotes = await quoteRepository.FindAsync(q => assignmentIds.Contains(q.AssignmentId)
            && (q.Status == QuoteStatus.Pending || q.Status == QuoteStatus.Approved), cancellationToken);
        var waiting = quotes.Where(q => q.Status == QuoteStatus.Pending).Select(q => q.AssignmentId).ToHashSet();
        // The owner wants an approved quote first and none is waiting or approved: the technician has to send one.
        var quoted = quotes.Select(q => q.AssignmentId).ToHashSet();
        var needsQuote = filtered.Where(r => r.QuoteRequired && r.AssignmentStatus == AssignmentStatus.Active
                && r.Progress is TaskProgress.Accepted or TaskProgress.InProgress && !quoted.Contains(r.AssignmentId))
            .Select(r => r.AssignmentId).ToHashSet();
        var prices = quotes.Where(q => q.Status == QuoteStatus.Approved).GroupBy(q => q.AssignmentId)
            .ToDictionary(g => g.Key, g => g.MaxBy(q => q.DecidedAt)!.ToApprovedPrice());
        var required = filtered.Where(r => r.QuoteRequired).Select(r => r.AssignmentId).ToHashSet();
        // BR-38: the latest approved quote still waits for the resident (or was refused): the work is blocked too.
        var resident = prices.Where(p => !p.Value.IsSettled).Select(p => p.Key).ToHashSet();
        // A booking that clashes with work the technician already accepted (with any owner) cannot be accepted.
        var clashes = await schedule.FindClashesAsync(
            filtered.Where(r => r.Progress == TaskProgress.Assigned).Select(r => r.RequestId).ToList(), cancellationToken);
        return mapper.Map<List<MaintenanceTaskSummaryResponse>>(filtered)
            .Select(s => s with
            {
                HasPendingQuote = waiting.Contains(s.AssignmentId), AwaitingResident = resident.Contains(s.AssignmentId),
                NeedsQuote = needsQuote.Contains(s.AssignmentId),
                VisitPurpose = MaintenanceVisit.PurposeOf(required.Contains(s.AssignmentId), s.Progress, s.ScheduledAt, prices.GetValueOrDefault(s.AssignmentId)),
                NeedsRepairDate = s.AssignmentStatus == AssignmentStatus.Active
                                  && MaintenanceVisit.NeedsRepairDate(s.Progress, s.ScheduledAt, prices.GetValueOrDefault(s.AssignmentId)),
                ScheduleConflict = s.AssignmentStatus == AssignmentStatus.Active && clashes.Contains(s.RequestId),
            })
            .ToList();
    }
}
