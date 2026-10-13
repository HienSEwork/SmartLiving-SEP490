namespace SmartLiving.Api.Features.Utilities;

/// <summary>FE-07/FE-08 business logic (owner: PhucNV).</summary>
public interface IUtilityService
{
    Task<IReadOnlyList<MeterReadingResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the meter reading does not exist.</exception>
    Task<MeterReadingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
