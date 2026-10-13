using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Administration;

public sealed class AdministrationProfile : Profile
{
    public AdministrationProfile()
    {
        CreateMap<User, UserAdminResponse>();
    }
}
