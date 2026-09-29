using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>FE-01 data access for <see cref="User"/>.</summary>
public interface IUserRepository : IGenericRepository<User>
{
    /// <summary>Tracked; <paramref name="normalizedEmail"/> must already be trimmed and lower-case.</summary>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
}
