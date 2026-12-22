using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class TechnicianBusyTimeRepository(SmartLivingDbContext context)
    : GenericRepository<TechnicianBusyTime>(context), ITechnicianBusyTimeRepository
{
    public async Task<IReadOnlyList<TechnicianBusyTime>> ListOverlappingAsync(Guid userId, DateTime after, DateTime before,
        CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(b => b.UserId == userId && b.EndAt > after && b.StartAt < before)
            .OrderBy(b => b.StartAt)
            .ToListAsync(cancellationToken);
}
