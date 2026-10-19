using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class MiniHouseProfile : Profile
{
    public MiniHouseProfile()
    {
        // Counts come from IRoomRepository.CountByMiniHouseAsync (see MiniHouseService).
        CreateMap<MiniHouse, MiniHouseResponse>()
            .ForCtorParam(nameof(MiniHouseResponse.RoomCount), o => o.MapFrom(_ => 0))
            .ForCtorParam(nameof(MiniHouseResponse.OccupiedRooms), o => o.MapFrom(_ => 0));

        CreateMap<MiniHouseDocument, MiniHouseDocumentResponse>();
    }
}

