using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class TechnicianProfile : Profile
{
    public TechnicianProfile()
    {
        // OpenTaskCount is not stored on the technician; the handlers fill it in with `with { OpenTaskCount = n }`.
        CreateMap<Technician, TechnicianResponse>()
            .ForCtorParam(nameof(TechnicianResponse.OpenTaskCount), o => o.MapFrom(_ => 0));
        CreateMap<MaintenanceTaskRow, TechnicianAssignmentResponse>();
    }
}
