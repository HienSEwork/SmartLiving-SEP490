using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>FE-01 data access for <see cref="AuthOtp"/>.</summary>
public interface IAuthOtpRepository : IGenericRepository<AuthOtp>
{
    /// <summary>Most recent code of a purpose (tracked).</summary>
    Task<AuthOtp?> GetLatestAsync(Guid userId, string purpose, CancellationToken cancellationToken);

    /// <summary>Codes of a purpose that are not consumed yet (tracked).</summary>
    Task<IReadOnlyList<AuthOtp>> ListOpenAsync(Guid userId, string purpose, CancellationToken cancellationToken);
}
