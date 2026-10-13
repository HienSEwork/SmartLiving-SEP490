using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Residents;

public sealed class ResidentProfile : Profile
{
    public ResidentProfile()
    {
        CreateMap<Resident, ResidentResponse>();
    }
}
