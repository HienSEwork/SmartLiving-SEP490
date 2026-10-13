using AutoMapper;
using SmartLiving.Infrastructure.Maps;

namespace SmartLiving.Api.Features.Discovery;

public sealed class DiscoveryProfile : Profile
{
    public DiscoveryProfile()
    {
        CreateMap<MapPlace, NearbyResponse>();
    }
}
