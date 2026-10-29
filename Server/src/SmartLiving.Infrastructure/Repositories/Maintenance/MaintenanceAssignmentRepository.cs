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
                    a.QuoteRequired, a.CostLimit))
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
}
