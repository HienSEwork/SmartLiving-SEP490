using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

internal static class MiniHouseMapping
{
    /// <summary>Maps a Mini-House and fills in its room totals when the house has rooms.</summary>
    public static MiniHouseResponse ToResponse(this IMapper mapper, MiniHouse house, IReadOnlyDictionary<Guid, RoomCount> counts)
    {
        var response = mapper.Map<MiniHouseResponse>(house);
        return counts.TryGetValue(house.Id, out var count)
            ? response with { RoomCount = count.Total, OccupiedRooms = count.Occupied }
            : response;
    }
}
