using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 read model returned to clients.</summary>
public sealed record LocalServiceResponse(Guid Id, Guid ProviderId, Guid CategoryId, string Name,
    string? Description, decimal? PriceFrom, decimal? PriceTo, string? OpeningHours, string PublishStatus,
    string? PriceNote, string? ImageUrl, string? RejectReason, Guid? ReviewedBy, DateTime? ReviewedAt,
    decimal? Latitude, decimal? Longitude, DateTime CreatedAt, DateTime UpdatedAt);

public sealed record SaveLocalServiceRequest(Guid CategoryId, string Name, string? Description,
    decimal? PriceFrom, decimal? PriceTo, string? PriceNote, string? OpeningHours, string? ImageUrl,
    decimal? Latitude, decimal? Longitude);
public sealed record ReviewLocalServiceRequest(bool Approved, string? Reason);
public sealed record PublishLocalServiceRequest(bool Published);
public sealed record ServiceCategoryResponse(Guid Id, string Code, string Name, string? Icon, int SortOrder, bool IsActive);
public sealed record SaveServiceCategoryRequest(string Code, string Name, string? Icon, int SortOrder, bool IsActive);
