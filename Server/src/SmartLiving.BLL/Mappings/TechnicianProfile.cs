using AutoMapper;
using SmartLiving.BLL.DTOs.Technicians;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class TechnicianProfile : Profile
{
    public TechnicianProfile()
    {
        CreateMap<Technician, TechnicianResponse>();
    }
}
