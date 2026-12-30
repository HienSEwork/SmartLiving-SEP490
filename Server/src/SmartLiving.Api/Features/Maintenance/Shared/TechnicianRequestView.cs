using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// The part of a request a technician may see: their own work in full, the repairs done before them (what was tried, why it
/// failed) without any price, and nothing of the technician who replaced them.
/// </summary>
public sealed class TechnicianRequestView
{
    private readonly HashSet<Guid> _mine;
    private readonly HashSet<Guid> _visible;
    private readonly DateTime? _replacedAt;

    /// <param name="assignments">Every assignment of the request, oldest first.</param>
    /// <param name="technicianIds">Roster entries of the signed-in technician.</param>
    public TechnicianRequestView(IReadOnlyList<MaintenanceAssignmentRow> assignments, IReadOnlySet<Guid> technicianIds)
    {
        _mine = assignments.Where(a => technicianIds.Contains(a.TechnicianId)).Select(a => a.Id).ToHashSet();
        var last = assignments.ToList().FindLastIndex(a => _mine.Contains(a.Id));
        _visible = assignments.Take(last + 1).Select(a => a.Id).ToHashSet();
        _replacedAt = last + 1 < assignments.Count ? assignments[last + 1].AssignedAt : null;
    }

    /// <summary>Another technician took the request over: its later events and its cost assessment are not theirs to see.</summary>
    public bool IsReplaced => _replacedAt is not null;

    public bool IsMine(Guid assignmentId) => _mine.Contains(assignmentId);

    public bool SeesAssignment(Guid assignmentId) => _visible.Contains(assignmentId);

    public bool SeesEvent(MaintenanceEventRow entry) => entry.AssignmentId is { } assignmentId
        ? IsMine(assignmentId) || (SeesAssignment(assignmentId) && !MaintenanceEventAction.IsCost(entry.Action))
        : _replacedAt is null || entry.CreatedAt < _replacedAt;
}
