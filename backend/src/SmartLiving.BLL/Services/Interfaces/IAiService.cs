using SmartLiving.BLL.DTOs.Ai;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-21 business logic (owner: AnNCH).</summary>
public interface IAiService
{
    Task<IReadOnlyList<AiDiagnosisResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the AI diagnosis does not exist.</exception>
    Task<AiDiagnosisResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
