using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class OccupancyProfile : Profile
{
    public OccupancyProfile()
    {
        CreateMap<Occupancy, OccupancyResponse>();
    }
}
