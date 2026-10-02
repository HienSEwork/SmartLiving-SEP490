using SmartLiving.BLL.DTOs.MiniHouses;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-03 Mini-House business logic (owner: HienNN).</summary>
public interface IMiniHouseService
{
    /// <summary>Active Mini-Houses with their room and occupancy counts.</summary>
    Task<IReadOnlyList<MiniHouseResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the Mini-House does not exist.</exception>
    Task<MiniHouseResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
