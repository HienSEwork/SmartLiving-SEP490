using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;


namespace SmartLiving.Infrastructure.Repositories;

public sealed class MiniHouseDocumentRepository(SmartLivingDbContext context)
    : GenericRepository<MiniHouseDocument>(context), IMiniHouseDocumentRepository
{
    public async Task<IReadOnlyList<MiniHouseDocument>> ListByMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(d => d.MiniHouseId == miniHouseId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync(cancellationToken);

    public async Task<int> CountByMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        await Set.CountAsync(d => d.MiniHouseId == miniHouseId, cancellationToken);
}

