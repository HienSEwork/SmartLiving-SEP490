namespace SmartLiving.Api.Features.Discovery;

/// <summary>FE-15 nearby search around a point (query string).</summary>
public sealed record NearbySearchRequest(double? Latitude = null, double? Longitude = null, int RadiusMeters = 1000,
    string? Keyword = null, Guid? CategoryId = null);

/// <summary>FE-15 nearby place.</summary>
public sealed record NearbyResponse(string PlaceId, string Name, double Latitude, double Longitude, double DistanceMeters, string Source);

/// <summary>A real, published local listing with its approved provider's public contact information.</summary>
public sealed record DiscoveryServiceResponse
{
    public Guid Id { get; init; }
    public string PlaceId => Id.ToString();
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public Guid CategoryId { get; init; }
    /// <summary>Names of every active category of the service, separated by commas.</summary>
    public string CategoryName { get; init; } = string.Empty;
    public Guid ProviderId { get; init; }
    public string ProviderName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public decimal? PriceFrom { get; init; }
    public decimal? PriceTo { get; init; }
    public string? PriceNote { get; init; }
    public string? OpeningHours { get; init; }
    public string? ImageUrl { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public double? DistanceMeters { get; init; }
    public string Source => "SmartLiving";
    /// <summary>Photos of the business (shop front first); only the detail of one service fills them.</summary>
    public IReadOnlyList<DiscoveryPhoto> Photos { get; init; } = [];
    /// <summary>Photos of this service itself, in the provider's order (detail only); open with <c>GET api/v1/local-services/photos/{id}</c>.</summary>
    public IReadOnlyList<Guid> ServicePhotoIds { get; init; } = [];
}

/// <summary>A business photo; open it with <c>GET api/v1/providers/photos/{id}</c>.</summary>
public sealed record DiscoveryPhoto(Guid Id, string Kind);
