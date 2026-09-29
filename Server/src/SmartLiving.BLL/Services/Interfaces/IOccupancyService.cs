using SmartLiving.BLL.DTOs.Occupancies;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-06 business logic (owner: HienNN).</summary>
public interface IOccupancyService
{
    Task<IReadOnlyList<OccupancyResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the occupancy does not exist.</exception>
    Task<OccupancyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
