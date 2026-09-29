using Microsoft.EntityFrameworkCore;
using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class MiniHouseRepository(SmartLivingDbContext context)
    : GenericRepository<MiniHouse>(context), IMiniHouseRepository
{
    public async Task<IReadOnlyList<MiniHouse>> ListActiveAsync(CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(h => h.Status == ActiveStatus.Active)
            .OrderBy(h => h.Name)
            .ToListAsync(cancellationToken);
}
