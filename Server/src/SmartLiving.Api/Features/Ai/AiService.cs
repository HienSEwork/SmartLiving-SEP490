using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class AiService(IAiDiagnosisRepository aiDiagnosisRepository, IMapper mapper) : IAiService
{
    public async Task<IReadOnlyList<AiDiagnosisResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await aiDiagnosisRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<AiDiagnosisResponse>>(entities);
    }

    public async Task<AiDiagnosisResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await aiDiagnosisRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("AI diagnosis");
        return mapper.Map<AiDiagnosisResponse>(entity);
    }
}
