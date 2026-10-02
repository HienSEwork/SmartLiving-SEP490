using AutoMapper;
using SmartLiving.BLL.DTOs.Residents;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class ResidentProfile : Profile
{
    public ResidentProfile()
    {
        CreateMap<Resident, ResidentResponse>();
    }
}
