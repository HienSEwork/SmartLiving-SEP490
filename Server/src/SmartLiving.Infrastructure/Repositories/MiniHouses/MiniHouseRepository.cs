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

    public async Task<IReadOnlyList<MiniHouse>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(h => h.OwnerId == ownerId)
            .OrderByDescending(h => h.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<bool> ExistsNameForOwnerAsync(Guid ownerId, string name, Guid? excludeId, CancellationToken cancellationToken) =>
        await Set.AnyAsync(h => h.OwnerId == ownerId && h.Name == name && (!excludeId.HasValue || h.Id != excludeId.Value), cancellationToken);
}

