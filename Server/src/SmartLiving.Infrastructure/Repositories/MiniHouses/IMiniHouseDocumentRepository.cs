using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-03 data access for <see cref="MiniHouseDocument"/>.</summary>
public interface IMiniHouseDocumentRepository : IGenericRepository<MiniHouseDocument>
{
    Task<IReadOnlyList<MiniHouseDocument>> ListByMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken);
    Task<int> CountByMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken);
}

