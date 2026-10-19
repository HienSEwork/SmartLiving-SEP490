using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-03 data access for <see cref="MiniHouse"/>.</summary>
public interface IMiniHouseRepository : IGenericRepository<MiniHouse>
{
    /// <summary>Active Mini-Houses ordered by name (not tracked).</summary>
    Task<IReadOnlyList<MiniHouse>> ListActiveAsync(CancellationToken cancellationToken);

    /// <summary>All Mini-Houses belonging to an owner ordered by creation date (not tracked).</summary>
    Task<IReadOnlyList<MiniHouse>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>True when the owner already has a Mini-House with this name (excluding optional id for update).</summary>
    Task<bool> ExistsNameForOwnerAsync(Guid ownerId, string name, Guid? excludeId, CancellationToken cancellationToken);
}

