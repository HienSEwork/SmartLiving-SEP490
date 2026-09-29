using SmartLiving.BLL.DTOs.Utilities;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-07/FE-08 business logic (owner: PhucNV).</summary>
public interface IUtilityService
{
    Task<IReadOnlyList<MeterReadingResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the meter reading does not exist.</exception>
    Task<MeterReadingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
