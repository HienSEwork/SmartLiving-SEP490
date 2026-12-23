using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceAssignmentRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceAssignment>(context), IMaintenanceAssignmentRepository
{
    public Task<MaintenanceAssignment?> GetActiveForRequestAsync(Guid requestId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(a => a.RequestId == requestId && a.Status == AssignmentStatus.Active, cancellationToken);

    public async Task<IReadOnlyList<MaintenanceAssignmentRow>> ListForRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var rows = await (
                from a in Set.AsNoTracking()
                join t in Context.Technicians on a.TechnicianId equals t.Id
                join task in Context.MaintenanceTasks on a.Id equals task.AssignmentId into tasks
                from task in tasks.DefaultIfEmpty()
                where a.RequestId == requestId
                select new MaintenanceAssignmentRow(a.Id, a.RequestId, t.Id, t.FullName, t.Phone, t.Specialty, t.UserId,
                    a.AssignedBy, a.AssignedAt, a.ScheduledAt, a.Note, a.Status, a.UpdatedAt,
                    task == null ? null : task.Id,
                    task == null ? null : task.Progress,
                    task == null ? null : task.Note,
                    task == null ? null : task.Result,
                    task == null ? null : task.FailureReason,
                    task == null ? null : task.MaterialCost,
                    task == null ? null : task.LaborCost,
                    task == null ? null : task.StartedAt,
                    task == null ? null : task.CompletedAt,
                    a.QuoteRequired, a.CostLimit,
                    task == null ? null : task.FailureCode,
                    a.DurationMinutes))
            .ToListAsync(cancellationToken);
        return rows.OrderBy(r => r.AssignedAt).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountOpenByTechnicianAsync(
        IReadOnlyCollection<Guid> technicianIds, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(a => technicianIds.Contains(a.TechnicianId) && a.Status == AssignmentStatus.Active)
            .GroupBy(a => a.TechnicianId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

    /// <summary>Longest time one appointment can block: rows that start earlier than this before a moment cannot reach it.</summary>
    private static readonly TimeSpan LongestSpan =
        TimeSpan.FromMinutes(MaintenanceAssignment.MaxDurationMinutes) + TakenAppointmentRow.RestGap;

    private static TakenAppointmentRow Taken(DateTime at, int? durationMinutes) =>
        new(at, at.AddMinutes(durationMinutes ?? MaintenanceAssignment.LegacyDurationMinutes));

    public async Task<IReadOnlyList<TakenAppointmentRow>> ListTakenAppointmentsAsync(Guid technicianUserId, DateTime start, DateTime until,
        Guid? exceptAssignmentId, CancellationToken cancellationToken)
    {
        var earliest = start - LongestSpan;
        var rows = await (
                from a in Set.AsNoTracking()
                join t in Context.Technicians on a.TechnicianId equals t.Id
                join task in Context.MaintenanceTasks on a.Id equals task.AssignmentId
                where t.UserId == technicianUserId
                      && a.Status == AssignmentStatus.Active
                      && (task.Progress == TaskProgress.Accepted || task.Progress == TaskProgress.InProgress)
                      && a.ScheduledAt != null && a.ScheduledAt > earliest && a.ScheduledAt < until
                      && (exceptAssignmentId == null || a.Id != exceptAssignmentId)
                select new { At = a.ScheduledAt!.Value, a.DurationMinutes })
            .ToListAsync(cancellationToken);
        return rows.Select(r => Taken(r.At, r.DurationMinutes)).Where(r => r.Overlaps(start, until)).OrderBy(r => r.Start).ToList();
    }

    public async Task<IReadOnlyList<WaitingAppointmentRow>> ListWaitingAppointmentsAsync(Guid technicianUserId, DateTime after,
        DateTime before, Guid exceptAssignmentId, CancellationToken cancellationToken) =>
        await (
                from a in Set.AsNoTracking()
                join t in Context.Technicians on a.TechnicianId equals t.Id
                join task in Context.MaintenanceTasks on a.Id equals task.AssignmentId
                where t.UserId == technicianUserId
                      && a.Status == AssignmentStatus.Active
                      && task.Progress == TaskProgress.Assigned
                      && a.ScheduledAt != null && a.ScheduledAt > after && a.ScheduledAt < before
                      && a.Id != exceptAssignmentId
                select new WaitingAppointmentRow(a.Id, a.RequestId, t.FullName))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> FindScheduleClashesAsync(IReadOnlyCollection<Guid> requestIds, TimeSpan shortestSpan,
        CancellationToken cancellationToken)
    {
        if (requestIds.Count == 0)
        {
            return new HashSet<Guid>();
        }
        var waiting = await (
                from a in Set.AsNoTracking()
                join t in Context.Technicians on a.TechnicianId equals t.Id
                join task in Context.MaintenanceTasks on a.Id equals task.AssignmentId
                where requestIds.Contains(a.RequestId)
                      && a.Status == AssignmentStatus.Active
                      && task.Progress == TaskProgress.Assigned
                      && a.ScheduledAt != null && t.UserId != null
                select new { a.RequestId, UserId = t.UserId!.Value, At = a.ScheduledAt!.Value })
            .ToListAsync(cancellationToken);
        if (waiting.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var users = waiting.Select(w => w.UserId).Distinct().ToList();
        var after = waiting.Min(w => w.At);
        var before = waiting.Max(w => w.At) + shortestSpan;
        var earliest = after - LongestSpan;
        var accepted = await (
                from a in Set.AsNoTracking()
                join t in Context.Technicians on a.TechnicianId equals t.Id
                join task in Context.MaintenanceTasks on a.Id equals task.AssignmentId
                where t.UserId != null && users.Contains(t.UserId.Value)
                      && a.Status == AssignmentStatus.Active
                      && (task.Progress == TaskProgress.Accepted || task.Progress == TaskProgress.InProgress)
                      && a.ScheduledAt != null && a.ScheduledAt > earliest && a.ScheduledAt < before
                select new { UserId = t.UserId!.Value, At = a.ScheduledAt!.Value, a.DurationMinutes })
            .ToListAsync(cancellationToken);
        var taken = accepted.ConvertAll(x => new { x.UserId, Work = Taken(x.At, x.DurationMinutes) });

        var blocked = await Context.Set<TechnicianBusyTime>().AsNoTracking()
            .Where(b => users.Contains(b.UserId) && b.EndAt > after && b.StartAt < before)
            .Select(b => new { b.UserId, b.StartAt, b.EndAt })
            .ToListAsync(cancellationToken);

        return waiting
            .Where(w => taken.Exists(x => x.UserId == w.UserId && x.Work.Overlaps(w.At, w.At + shortestSpan))
                        || blocked.Exists(b => b.UserId == w.UserId && b.EndAt > w.At && b.StartAt < w.At + shortestSpan))
            .Select(w => w.RequestId)
            .ToHashSet();
    }
}
