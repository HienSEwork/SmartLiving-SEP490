namespace SmartLiving.BLL.DTOs.LocalServices;

/// <summary>FE-18 read model returned to clients.</summary>
public sealed record LocalServiceResponse(Guid Id, Guid ProviderId, Guid CategoryId, string Name, string? Description, decimal? PriceFrom, decimal? PriceTo, string? OpeningHours, string PublishStatus);
