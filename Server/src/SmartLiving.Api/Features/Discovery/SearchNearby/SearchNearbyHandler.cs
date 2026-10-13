using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Maps;

namespace SmartLiving.Api.Features.Discovery;

public sealed class SearchNearbyHandler(IMapsClient mapsClient, IMapper mapper)
{
    private const int MaxRadiusMeters = 5000;

    /// <exception cref="BusinessException">MSG03 when the coordinates or radius are out of range.</exception>
    public async Task<IReadOnlyList<NearbyResponse>> HandleAsync(NearbySearchRequest request, CancellationToken cancellationToken)
    {
        if (request.Latitude is < -90 or > 90)
        {
            throw Invalid("latitude");
        }
        if (request.Longitude is < -180 or > 180)
        {
            throw Invalid("longitude");
        }
        if (request.RadiusMeters is <= 0 or > MaxRadiusMeters)
        {
            throw Invalid("radiusMeters");
        }
        var places = await mapsClient.SearchNearbyAsync(request.Latitude, request.Longitude, request.RadiusMeters, cancellationToken);
        return mapper.Map<List<NearbyResponse>>(places.OrderBy(p => p.DistanceMeters));
    }

    private static BusinessException Invalid(string field) =>
        new(ErrorKind.Validation, "MSG03", "Invalid input. Please check again.", field);
}
