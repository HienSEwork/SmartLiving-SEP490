namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 read model returned to clients.</summary>
public sealed record LocalServiceResponse(Guid Id, Guid ProviderId, Guid CategoryId, string Name,
    string? Description, decimal? PriceFrom, decimal? PriceTo, string? OpeningHours, string PublishStatus,
    string? PriceNote, string? ImageUrl, string? RejectReason, Guid? ReviewedBy, DateTime? ReviewedAt,
    decimal? Latitude, decimal? Longitude, DateTime CreatedAt, DateTime UpdatedAt,
    Guid? SponsorConfirmedBy = null, DateTime? SponsorConfirmedAt = null, IReadOnlyList<Guid>? CategoryIds = null, string? Address = null);

/// <summary>
/// Listing fields the provider fills in (create and update). <c>PhotoIds</c> is the full ordered list of the service's
/// photos, uploaded beforehand; leaving it out keeps the current photos.
/// <c>CategoryIds</c> is the full list of categories; leaving it out means the single <c>CategoryId</c>.
/// <c>Address</c> goes with the coordinates; without them the service uses the location stored on the provider profile.
/// </summary>
public sealed record SaveLocalServiceRequest(Guid CategoryId, string Name, string? Description,
    decimal? PriceFrom, decimal? PriceTo, string? PriceNote, string? OpeningHours, string? ImageUrl,
    decimal? Latitude, decimal? Longitude, IReadOnlyList<Guid>? PhotoIds = null, IReadOnlyList<Guid>? CategoryIds = null, string? Address = null);

/// <summary>A photo of a service; open it with <c>GET api/v1/local-services/photos/{id}</c>.</summary>
public sealed record ServicePhotoResponse(Guid Id);

/// <summary>A service category (administrators also see inactive ones).</summary>
public sealed record ServiceCategoryResponse(Guid Id, string Code, string Name, string? Icon, int SortOrder, bool IsActive);

/// <summary>Category fields (create and update).</summary>
public sealed record SaveServiceCategoryRequest(string Code, string Name, string? Icon, int SortOrder, bool IsActive);
