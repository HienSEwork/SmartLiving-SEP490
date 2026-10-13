namespace SmartLiving.Api.Features.Ai;

/// <summary>FE-21 business logic (owner: AnNCH).</summary>
public interface IAiService
{
    Task<IReadOnlyList<AiDiagnosisResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the AI diagnosis does not exist.</exception>
    Task<AiDiagnosisResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
