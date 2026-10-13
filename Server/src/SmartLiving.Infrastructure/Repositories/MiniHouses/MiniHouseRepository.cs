using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MiniHouseRepository(SmartLivingDbContext context)
    : GenericRepository<MiniHouse>(context), IMiniHouseRepository
{
    public async Task<IReadOnlyList<MiniHouse>> ListActiveAsync(CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(h => h.Status == ActiveStatus.Active)
            .OrderBy(h => h.Name)
            .ToListAsync(cancellationToken);
}
