using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-09 data access for <see cref="UtilityTariff"/>.</summary>
public interface IUtilityTariffRepository : IGenericRepository<UtilityTariff>
{
    /// <summary>Every tariff of the Mini-Houses (not tracked), oldest first, to price meter readings.</summary>
    Task<IReadOnlyList<UtilityTariff>> ListForMiniHousesAsync(IReadOnlyCollection<Guid> miniHouseIds, CancellationToken cancellationToken);

    /// <summary>The tariffs of one Mini-House and utility (tracked), oldest first, to change the price.</summary>
    Task<List<UtilityTariff>> ListTrackedAsync(Guid miniHouseId, string utilityType, CancellationToken cancellationToken);

    /// <summary>Active Mini-Houses of the owner (BR-10), by name.</summary>
    Task<IReadOnlyList<TariffHouseRow>> ListOwnerHousesAsync(Guid ownerId, CancellationToken cancellationToken);
}

/// <summary>A Mini-House whose prices the owner sets.</summary>
public sealed record TariffHouseRow(Guid Id, string Name);
