using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class GetMiniHouseByIdHandler(IMiniHouseRepository miniHouseRepository, IRoomRepository roomRepository, IMapper mapper)
{
    public async Task<MiniHouseResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var house = await miniHouseRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("Mini-House");
        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }
}
