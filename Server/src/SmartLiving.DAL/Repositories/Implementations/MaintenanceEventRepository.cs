using Microsoft.EntityFrameworkCore;
using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class MaintenanceEventRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceEvent>(context), IMaintenanceEventRepository
{
    public async Task<IReadOnlyList<MaintenanceEventRow>> ListForRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var rows = await (
                from e in Set.AsNoTracking()
                join u in Context.Users on e.ActorUserId equals u.Id
                where e.RequestId == requestId
                select new MaintenanceEventRow(e.Id, e.RequestId, e.AssignmentId, e.Action, e.FromStatus, e.ToStatus,
                    e.Note, u.Id, u.DisplayName, u.Role, e.CreatedAt))
            .ToListAsync(cancellationToken);
        return rows.OrderBy(r => r.CreatedAt).ToList();
    }
}
