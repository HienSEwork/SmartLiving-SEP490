using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class GetDiagnosisByIdHandler(IAiDiagnosisRepository aiDiagnosisRepository, IMapper mapper)
{
    public async Task<AiDiagnosisResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await aiDiagnosisRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("AI diagnosis");
        return mapper.Map<AiDiagnosisResponse>(entity);
    }
}
