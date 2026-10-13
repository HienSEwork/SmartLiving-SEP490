using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class OccupancyService(IOccupancyRepository occupancyRepository, IMapper mapper) : IOccupancyService
{
    public async Task<IReadOnlyList<OccupancyResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await occupancyRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<OccupancyResponse>>(entities);
    }

    public async Task<OccupancyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await occupancyRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("occupancy");
        return mapper.Map<OccupancyResponse>(entity);
    }
}
