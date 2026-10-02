namespace SmartLiving.BLL.Integrations.Maps;

public sealed record MapPlace(string PlaceId, string Name, double Latitude, double Longitude, double DistanceMeters,
    DateTimeOffset RetrievedAt, string Source);

/// <summary>Nearby-place search for FE-15/FE-16 (owner: VinhLT).</summary>
public interface IMapsClient
{
    Task<IReadOnlyList<MapPlace>> SearchNearbyAsync(double latitude, double longitude, int radiusMeters, CancellationToken cancellationToken);
}

/// <summary>Google Places adapter. Returns no places until <c>GoogleMaps:ApiKey</c> is configured and the call is implemented (FE-16).</summary>
public sealed class GoogleMapsClient : IMapsClient
{
    public Task<IReadOnlyList<MapPlace>> SearchNearbyAsync(double latitude, double longitude, int radiusMeters, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MapPlace>>(Array.Empty<MapPlace>());
}
