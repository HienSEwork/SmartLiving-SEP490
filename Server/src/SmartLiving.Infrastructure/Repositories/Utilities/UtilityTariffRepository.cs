using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class UtilityTariffRepository(SmartLivingDbContext context)
    : GenericRepository<UtilityTariff>(context), IUtilityTariffRepository
{
    public async Task<IReadOnlyList<UtilityTariff>> ListForMiniHousesAsync(IReadOnlyCollection<Guid> miniHouseIds,
        CancellationToken cancellationToken) =>
        miniHouseIds.Count == 0
            ? []
            : await Set.AsNoTracking().Where(t => miniHouseIds.Contains(t.MiniHouseId))
                .OrderBy(t => t.EffectiveFrom).ToListAsync(cancellationToken);

    public Task<List<UtilityTariff>> ListTrackedAsync(Guid miniHouseId, string utilityType, CancellationToken cancellationToken) =>
        Set.Where(t => t.MiniHouseId == miniHouseId && t.UtilityType == utilityType)
            .OrderBy(t => t.EffectiveFrom).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TariffHouseRow>> ListOwnerHousesAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await Context.MiniHouses.AsNoTracking()
            .Where(h => h.OwnerId == ownerId && h.Status == ActiveStatus.Active)
            .OrderBy(h => h.Name)
            .Select(h => new TariffHouseRow(h.Id, h.Name))
            .ToListAsync(cancellationToken);
}
