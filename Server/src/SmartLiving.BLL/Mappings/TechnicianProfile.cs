using AutoMapper;
using SmartLiving.BLL.DTOs.Technicians;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class TechnicianProfile : Profile
{
    public TechnicianProfile()
    {
        // OpenTaskCount is not stored on the technician; the service fills it in with `with { OpenTaskCount = n }`.
        CreateMap<Technician, TechnicianResponse>()
            .ForCtorParam(nameof(TechnicianResponse.OpenTaskCount), o => o.MapFrom(_ => 0));
    }
}
