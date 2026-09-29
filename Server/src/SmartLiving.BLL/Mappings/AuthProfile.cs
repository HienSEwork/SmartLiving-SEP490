using AutoMapper;
using SmartLiving.BLL.DTOs.Auth;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class AuthProfile : Profile
{
    public AuthProfile()
    {
        CreateMap<User, AuthUserDto>();
    }
}
