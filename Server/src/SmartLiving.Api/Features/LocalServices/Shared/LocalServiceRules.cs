using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Errors and mapping helpers shared by the FE-18 use cases.</summary>
internal static class LocalServiceRules
{
    /// <summary>A listing-specific pin may sit at most this far from the provider's approved address.</summary>
    public const double MaxDistanceFromProviderMeters = 300;

    /// <summary>Active listings one provider may hold, so a single account cannot flood nearby search.</summary>
    public const int MaxActiveListingsPerProvider = 20;

    /// <summary>Great-circle distance in metres between two coordinates.</summary>
    public static double DistanceMeters(decimal latitude, decimal longitude, decimal otherLatitude, decimal otherLongitude)
    {
        const double radians = Math.PI / 180;
        var lat1 = (double)latitude * radians; var lat2 = (double)otherLatitude * radians;
        var dLat = lat2 - lat1; var dLon = ((double)otherLongitude - (double)longitude) * radians;
        var a = Math.Clamp(Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dLon / 2), 2), 0, 1);
        return 6371000 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "LOCAL_SERVICE_STATUS", message);
    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "LOCAL_SERVICE_VALIDATION", message, field);
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>The stored listing as a request, to re-validate it before submit, publish or approval.</summary>
    public static SaveLocalServiceRequest Current(LocalService s) => new(s.CategoryId, s.Name, s.Description,
        s.PriceFrom, s.PriceTo, s.PriceNote, s.OpeningHours, s.ImageUrl, s.Latitude, s.Longitude);

    public static void Apply(LocalService entity, SaveLocalServiceRequest request, DateTime now) =>
        entity.UpdateDetails(request.CategoryId, request.Name.Trim(), Clean(request.Description), request.PriceFrom,
            request.PriceTo, Clean(request.PriceNote), Clean(request.OpeningHours), Clean(request.ImageUrl), request.Latitude, request.Longitude, now);

    public static ServiceCategoryResponse MapCategory(ServiceCategory c) => new(c.Id, c.Code, c.Name, c.Icon, c.SortOrder, c.IsActive);
}
