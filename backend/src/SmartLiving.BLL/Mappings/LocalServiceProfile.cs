using AutoMapper;
using SmartLiving.BLL.DTOs.LocalServices;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class LocalServiceProfile : Profile
{
    public LocalServiceProfile()
    {
        CreateMap<LocalService, LocalServiceResponse>();
    }
}
