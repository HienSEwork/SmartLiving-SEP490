namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>A business photo; open it with <c>GET api/v1/providers/photos/{id}</c>.</summary>
public sealed record ProviderPhotoResponse(Guid Id, string Kind, DateTime CreatedAt);
