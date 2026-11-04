using AutoMapper;
using SmartLiving.Infrastructure.Maps;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Discovery;

public sealed class DiscoveryProfile : Profile
{
    public DiscoveryProfile()
    {
        CreateMap<MapPlace, NearbyResponse>();
        CreateMap<LocalService, DiscoveryServiceResponse>(MemberList.None);
    }

    public static DiscoveryServiceResponse Complete(DiscoveryServiceResponse response,
        SmartLiving.Domain.Entities.ServiceProvider provider, ServiceCategory category, double latitude, double longitude) =>
        response with { ProviderName = provider.BusinessName, Phone = provider.Phone, Address = provider.Address,
            CategoryName = category.Name, Latitude = latitude, Longitude = longitude,
            OpeningHours = response.OpeningHours ?? provider.OperatingHours };

    public static (double Latitude, double Longitude)? Location(LocalService listing, SmartLiving.Domain.Entities.ServiceProvider provider)
    {
        if (listing.Latitude.HasValue != listing.Longitude.HasValue) return null;
        var latitude = listing.Latitude ?? provider.Latitude;
        var longitude = listing.Longitude ?? provider.Longitude;
        if (!latitude.HasValue || !longitude.HasValue || latitude is < -90 or > 90 || longitude is < -180 or > 180) return null;
        return ((double)latitude.Value, (double)longitude.Value);
    }
}
