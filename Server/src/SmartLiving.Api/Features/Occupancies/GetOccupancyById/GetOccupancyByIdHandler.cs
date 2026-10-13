using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class GetOccupancyByIdHandler(IOccupancyRepository occupancyRepository, IMapper mapper)
{
    public async Task<OccupancyResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await occupancyRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("occupancy");
        return mapper.Map<OccupancyResponse>(entity);
    }
}
