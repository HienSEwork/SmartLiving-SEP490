using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class OccupancyProfile : Profile
{
    public OccupancyProfile()
    {
        CreateMap<Occupancy, OccupancyResponse>()
            .ForCtorParam(nameof(OccupancyResponse.RoomCode), o => o.MapFrom(_ => null as string))
            .ForCtorParam(nameof(OccupancyResponse.MiniHouseId), o => o.MapFrom(_ => Guid.Empty))
            .ForCtorParam(nameof(OccupancyResponse.MiniHouseName), o => o.MapFrom(_ => null as string))
            .ForCtorParam(nameof(OccupancyResponse.ResidentName), o => o.MapFrom(_ => null as string))
            .ForCtorParam(nameof(OccupancyResponse.ResidentPhone), o => o.MapFrom(_ => null as string))
            .ForCtorParam(nameof(OccupancyResponse.ResidentIdentityNo), o => o.MapFrom(_ => null as string));
    }
}
