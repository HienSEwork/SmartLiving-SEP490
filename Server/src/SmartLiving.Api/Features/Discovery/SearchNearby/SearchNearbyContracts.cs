namespace SmartLiving.Api.Features.Discovery;

/// <summary>FE-15 nearby search around a point (query string).</summary>
public sealed record NearbySearchRequest(double Latitude, double Longitude, int RadiusMeters = 1000);

/// <summary>FE-15 nearby place.</summary>
public sealed record NearbyResponse(string PlaceId, string Name, double Latitude, double Longitude, double DistanceMeters, string Source);
