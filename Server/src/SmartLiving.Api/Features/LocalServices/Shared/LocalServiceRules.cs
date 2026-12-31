using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Errors and mapping helpers shared by the FE-18 use cases.</summary>
internal static class LocalServiceRules
{
    /// <summary>Active listings one provider may hold, so a single account cannot flood nearby search.</summary>
    public const int MaxActiveListingsPerProvider = 20;

    public static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "LOCAL_SERVICE_STATUS", message);
    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "LOCAL_SERVICE_VALIDATION", message, field);
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>The stored listing as a request, to re-validate it before submit, publish or approval.</summary>
    public static SaveLocalServiceRequest Current(LocalService s) => new(s.CategoryId, s.Name, s.Description,
        s.PriceFrom, s.PriceTo, s.PriceNote, s.OpeningHours, s.ImageUrl, s.Latitude, s.Longitude, CategoryIds: s.CategoryIds, Address: s.Address);

    public static IReadOnlyList<Guid> Categories(SaveLocalServiceRequest request) => request.CategoryIds ?? [request.CategoryId];

    public static void Apply(LocalService entity, SaveLocalServiceRequest request, DateTime now)
    {
        entity.SetCategories(Categories(request), now);
        entity.UpdateDetails(entity.CategoryId, request.Name.Trim(), Clean(request.Description), request.PriceFrom,
            request.PriceTo, Clean(request.PriceNote), Clean(request.OpeningHours), Clean(request.ImageUrl), request.Latitude, request.Longitude, now,
            request.Latitude.HasValue ? Clean(request.Address) : null);
    }

    public static ServiceCategoryResponse MapCategory(ServiceCategory c) => new(c.Id, c.Code, c.Name, c.Icon, c.SortOrder, c.IsActive);
}
