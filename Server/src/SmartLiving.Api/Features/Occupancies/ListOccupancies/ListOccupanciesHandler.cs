using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class ListOccupanciesHandler(IOccupancyRepository occupancyRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<OccupancyResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await occupancyRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<OccupancyResponse>>(entities);
    }
}
