namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 read model returned to clients.</summary>
public sealed record ServiceProviderResponse(Guid Id, string BusinessName, string Phone, string Address,
    decimal? Latitude, decimal? Longitude, string? Description, string Status, string? RejectReason,
    DateTime CreatedAt, DateTime UpdatedAt, string? OperatingHours, DateTime? ReviewedAt,
    string? SuspendReason = null, DateTime? SuspendedAt = null, Guid? InvitedBy = null, string? InvitedByName = null);

/// <summary>
/// Who the provider is: name, phone and what they offer. Places and photos belong to each service (FE-18), so the address,
/// coordinates and opening hours are optional here; leaving them out keeps what an older profile already stores.
/// <see cref="InvitationCode"/> is optional and only read when the profile is created.
/// </summary>
public sealed record SaveProviderProfileRequest(string BusinessName, string Phone, string? Address = null,
    decimal? Latitude = null, decimal? Longitude = null, string? Description = null, string? OperatingHours = null, string? InvitationCode = null);
