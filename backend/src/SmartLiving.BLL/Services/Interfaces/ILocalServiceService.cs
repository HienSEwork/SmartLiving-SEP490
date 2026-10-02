using SmartLiving.BLL.DTOs.LocalServices;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-18 business logic (owner: VinhLT).</summary>
public interface ILocalServiceService
{
    Task<IReadOnlyList<LocalServiceResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the local service does not exist.</exception>
    Task<LocalServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
