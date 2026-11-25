using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-01 data access for <see cref="RefreshToken"/>.</summary>
public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
{
    /// <summary>Tracked.</summary>
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Unrevoked, unexpired tokens of a user (tracked).</summary>
    Task<IReadOnlyList<RefreshToken>> ListActiveAsync(Guid userId, DateTime now, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes every unrevoked token of a user in one statement, written immediately (not through the unit of work):
    /// a rotation running at the same time cannot slip a live token past a sign-out-everywhere.
    /// </summary>
    Task<int> RevokeAllActiveAsync(Guid userId, DateTime now, CancellationToken cancellationToken);
}
