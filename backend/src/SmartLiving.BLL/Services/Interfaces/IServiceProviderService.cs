using SmartLiving.BLL.DTOs.ServiceProviders;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-17 business logic (owner: VinhLT).</summary>
public interface IServiceProviderService
{
    Task<IReadOnlyList<ServiceProviderResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the service provider does not exist.</exception>
    Task<ServiceProviderResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
