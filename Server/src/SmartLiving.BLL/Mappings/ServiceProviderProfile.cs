using AutoMapper;
using SmartLiving.BLL.DTOs.ServiceProviders;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class ServiceProviderProfile : Profile
{
    public ServiceProviderProfile()
    {
        CreateMap<ServiceProvider, ServiceProviderResponse>();
    }
}
