using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-03 data access for <see cref="MiniHouse"/>.</summary>
public interface IMiniHouseRepository : IGenericRepository<MiniHouse>
{
    /// <summary>Active Mini-Houses ordered by name (not tracked).</summary>
    Task<IReadOnlyList<MiniHouse>> ListActiveAsync(CancellationToken cancellationToken);
}
