using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class ListMiniHousesHandler(IMiniHouseRepository miniHouseRepository, IRoomRepository roomRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<MiniHouseResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var houses = await miniHouseRepository.ListActiveAsync(cancellationToken);
        var counts = await roomRepository.CountByMiniHouseAsync(houses.Select(h => h.Id).ToList(), cancellationToken);
        return houses.Select(h => mapper.ToResponse(h, counts)).ToList();
    }
}
