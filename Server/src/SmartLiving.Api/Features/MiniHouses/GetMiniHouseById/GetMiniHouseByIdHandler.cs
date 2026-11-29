using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class GetMiniHouseByIdHandler(MiniHouseAccessService access, IRoomRepository roomRepository, IMapper mapper)
{
    public async Task<MiniHouseResponse> HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(id, actorId, isAdmin, cancellationToken);
        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }
}
