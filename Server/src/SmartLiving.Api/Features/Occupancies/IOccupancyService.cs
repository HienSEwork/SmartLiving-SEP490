namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 business logic (owner: HienNN).</summary>
public interface IOccupancyService
{
    Task<IReadOnlyList<OccupancyResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the occupancy does not exist.</exception>
    Task<OccupancyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
