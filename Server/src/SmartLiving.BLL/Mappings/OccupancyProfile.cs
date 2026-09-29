using AutoMapper;
using SmartLiving.BLL.DTOs.Occupancies;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class OccupancyProfile : Profile
{
    public OccupancyProfile()
    {
        CreateMap<Occupancy, OccupancyResponse>();
    }
}
