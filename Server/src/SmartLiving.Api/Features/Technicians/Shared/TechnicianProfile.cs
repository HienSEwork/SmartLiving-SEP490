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
            .ForCtorParam(nameof(TechnicianResponse.OpenTaskCount), o => o.MapFrom(_ => 0))
            .ForCtorParam(nameof(TechnicianResponse.AccountStatus),
                o => o.MapFrom(t => t.UserId != null ? TechnicianAccountStatus.Linked : TechnicianAccountStatus.None))
            .ForCtorParam(nameof(TechnicianResponse.InvitedEmail), o => o.MapFrom(_ => (string?)null))
            .ForCtorParam(nameof(TechnicianResponse.InvitationExpiresAt), o => o.MapFrom(_ => (DateTime?)null));
        CreateMap<MaintenanceTaskRow, TechnicianAssignmentResponse>();
    }
}
