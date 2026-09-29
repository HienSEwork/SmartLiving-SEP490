using SmartLiving.BLL.DTOs.Technicians;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-14 business logic (owner: LocTT).</summary>
public interface ITechnicianService
{
    Task<IReadOnlyList<TechnicianResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the technician does not exist.</exception>
    Task<TechnicianResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
