namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Administrator decision; <see cref="Reason"/> is required when rejecting.</summary>
public sealed record ReviewProviderRequest(bool Approved, string? Reason);
