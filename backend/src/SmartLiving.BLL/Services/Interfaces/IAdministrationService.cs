using SmartLiving.BLL.DTOs.Administration;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-20 business logic (owner: HienNN).</summary>
public interface IAdministrationService
{
    Task<IReadOnlyList<UserAdminResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the user does not exist.</exception>
    Task<UserAdminResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
