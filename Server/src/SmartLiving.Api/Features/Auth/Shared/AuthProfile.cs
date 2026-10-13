using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Auth;

public sealed class AuthProfile : Profile
{
    public AuthProfile()
    {
        CreateMap<User, AuthUserDto>();
    }
}
