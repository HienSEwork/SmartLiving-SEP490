namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 read model returned to clients.</summary>
public sealed record ServiceProviderResponse(Guid Id, string BusinessName, string Phone, string Address,
    decimal? Latitude, decimal? Longitude, string? Description, string Status, string? RejectReason,
    DateTime CreatedAt, DateTime UpdatedAt, string? OperatingHours, DateTime? ReviewedAt,
    string? SuspendReason = null, DateTime? SuspendedAt = null, Guid? InvitedBy = null, string? InvitedByName = null);

/// <summary>
/// Business profile fields the provider fills in (create and update). <see cref="InvitationCode"/> is required only when the
/// profile is created and ignored afterwards.
/// </summary>
public sealed record SaveProviderProfileRequest(string BusinessName, string Phone, string Address,
    decimal? Latitude, decimal? Longitude, string? Description, string? OperatingHours = null, string? InvitationCode = null);
