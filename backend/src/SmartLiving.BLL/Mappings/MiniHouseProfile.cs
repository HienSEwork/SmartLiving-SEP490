using AutoMapper;
using SmartLiving.BLL.DTOs.MiniHouses;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class MiniHouseProfile : Profile
{
    public MiniHouseProfile()
    {
        // Counts come from IRoomRepository.CountByMiniHouseAsync (see MiniHouseService).
        CreateMap<MiniHouse, MiniHouseResponse>()
            .ForCtorParam(nameof(MiniHouseResponse.RoomCount), o => o.MapFrom(_ => 0))
            .ForCtorParam(nameof(MiniHouseResponse.OccupiedRooms), o => o.MapFrom(_ => 0));
    }
}
