using AutoMapper;
using SmartLiving.BLL.DTOs.Administration;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class AdministrationProfile : Profile
{
    public AdministrationProfile()
    {
        CreateMap<User, UserAdminResponse>();
    }
}
