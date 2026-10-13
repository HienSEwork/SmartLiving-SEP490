using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

public sealed class ListResidentsHandler(IResidentRepository residentRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<ResidentResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await residentRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<ResidentResponse>>(entities);
    }
}
