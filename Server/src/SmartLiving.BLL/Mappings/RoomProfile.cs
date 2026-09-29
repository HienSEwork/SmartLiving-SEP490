using AutoMapper;
using SmartLiving.BLL.DTOs.Rooms;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class RoomProfile : Profile
{
    public RoomProfile()
    {
        CreateMap<Room, RoomResponse>();
    }
}
