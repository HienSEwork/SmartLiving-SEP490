namespace SmartLiving.BLL.DTOs.ServiceProviders;

/// <summary>FE-17 read model returned to clients.</summary>
public sealed record ServiceProviderResponse(Guid Id, string BusinessName, string Phone, string Address, decimal? Latitude, decimal? Longitude, string? Description, string Status);
