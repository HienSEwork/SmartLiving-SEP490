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
        SmartLiving.Domain.Entities.ServiceProvider provider, IEnumerable<ServiceCategory> categories, double latitude, double longitude) =>
        response with { ProviderName = provider.BusinessName, Phone = provider.Phone, Address = Address(response.Address, provider),
            CategoryName = string.Join(", ", categories.OrderBy(c => c.SortOrder).ThenBy(c => c.Name, StringComparer.Ordinal).Select(c => c.Name)), Latitude = latitude, Longitude = longitude,
            OpeningHours = response.OpeningHours ?? provider.OperatingHours };

    /// <summary>The service's own address, or the one stored on the provider profile for older services.</summary>
    public static string Address(string? own, SmartLiving.Domain.Entities.ServiceProvider provider) =>
        string.IsNullOrWhiteSpace(own) ? provider.Address : own;

    public static (double Latitude, double Longitude)? Location(LocalService listing, SmartLiving.Domain.Entities.ServiceProvider provider)
    {
        if (listing.Latitude.HasValue != listing.Longitude.HasValue) return null;
        var latitude = listing.Latitude ?? provider.Latitude;
        var longitude = listing.Longitude ?? provider.Longitude;
        if (!latitude.HasValue || !longitude.HasValue || latitude is < -90 or > 90 || longitude is < -180 or > 180) return null;
        return ((double)latitude.Value, (double)longitude.Value);
    }
}
