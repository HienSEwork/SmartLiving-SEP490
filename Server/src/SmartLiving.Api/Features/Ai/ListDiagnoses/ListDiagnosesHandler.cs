using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class ListDiagnosesHandler(IAiDiagnosisRepository aiDiagnosisRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<AiDiagnosisResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await aiDiagnosisRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<AiDiagnosisResponse>>(entities);
    }
}
