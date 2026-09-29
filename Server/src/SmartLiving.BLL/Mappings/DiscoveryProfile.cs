using AutoMapper;
using SmartLiving.BLL.DTOs.Discovery;
using SmartLiving.BLL.Integrations.Maps;

namespace SmartLiving.BLL.Mappings;

public sealed class DiscoveryProfile : Profile
{
    public DiscoveryProfile()
    {
        CreateMap<MapPlace, NearbyResponse>();
    }
}
