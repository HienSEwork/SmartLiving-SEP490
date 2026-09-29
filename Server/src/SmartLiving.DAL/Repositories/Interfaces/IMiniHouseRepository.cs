using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>FE-03 data access for <see cref="MiniHouse"/>.</summary>
public interface IMiniHouseRepository : IGenericRepository<MiniHouse>
{
    /// <summary>Active Mini-Houses ordered by name (not tracked).</summary>
    Task<IReadOnlyList<MiniHouse>> ListActiveAsync(CancellationToken cancellationToken);
}
