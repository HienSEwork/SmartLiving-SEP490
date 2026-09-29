using AutoMapper;
using SmartLiving.BLL.DTOs.MiniHouses;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class MiniHouseService(
    IMiniHouseRepository miniHouseRepository,
    IRoomRepository roomRepository,
    IMapper mapper) : IMiniHouseService
{
    public async Task<IReadOnlyList<MiniHouseResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var houses = await miniHouseRepository.ListActiveAsync(cancellationToken);
        var counts = await roomRepository.CountByMiniHouseAsync(houses.Select(h => h.Id).ToList(), cancellationToken);
        return houses.Select(h => WithCounts(h, counts)).ToList();
    }

    public async Task<MiniHouseResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var house = await miniHouseRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("Mini-House");
        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return WithCounts(house, counts);
    }

    private MiniHouseResponse WithCounts(MiniHouse house, IReadOnlyDictionary<Guid, RoomCount> counts)
    {
        var response = mapper.Map<MiniHouseResponse>(house);
        return counts.TryGetValue(house.Id, out var count)
            ? response with { RoomCount = count.Total, OccupiedRooms = count.Occupied }
            : response;
    }
}
