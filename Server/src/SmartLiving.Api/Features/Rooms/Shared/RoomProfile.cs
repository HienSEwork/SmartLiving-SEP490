using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Rooms;

public sealed class RoomProfile : Profile
{
    public RoomProfile()
    {
        CreateMap<Room, RoomResponse>();
    }
}
