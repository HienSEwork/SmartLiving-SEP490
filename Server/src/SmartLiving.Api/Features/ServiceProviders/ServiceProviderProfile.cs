using AutoMapper;
using SmartLiving.Domain.Entities;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ServiceProviderProfile : Profile
{
    public ServiceProviderProfile()
    {
        CreateMap<ServiceProvider, ServiceProviderResponse>();
    }
}
