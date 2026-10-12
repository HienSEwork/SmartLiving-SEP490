using SmartLiving.BLL.DTOs.ServiceProviders;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-17 business logic (owner: VinhLT).</summary>
public interface IServiceProviderService
{
    Task<IReadOnlyList<ServiceProviderResponse>> ListAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceProviderResponse>> ListManagementAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the service provider does not exist.</exception>
    Task<ServiceProviderResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<ServiceProviderResponse?> GetMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<ServiceProviderResponse> CreateAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken);
    Task<ServiceProviderResponse> UpdateMineAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken);
    Task<ServiceProviderResponse> SubmitMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<ServiceProviderResponse> DeactivateMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<ServiceProviderResponse> DeactivateAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceProviderResponse> ReviewAsync(Guid id, Guid reviewerId, ReviewProviderRequest request, CancellationToken cancellationToken);
}
