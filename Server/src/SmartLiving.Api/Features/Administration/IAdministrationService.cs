namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 business logic (owner: HienNN).</summary>
public interface IAdministrationService
{
    Task<IReadOnlyList<UserAdminResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the user does not exist.</exception>
    Task<UserAdminResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
