using SmartLiving.BLL.DTOs.Residents;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-05 business logic (owner: LocTT).</summary>
public interface IResidentService
{
    Task<IReadOnlyList<ResidentResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the resident does not exist.</exception>
    Task<ResidentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
