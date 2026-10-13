namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Administrator decision; <see cref="Reason"/> is required when rejecting.</summary>
public sealed record ReviewLocalServiceRequest(bool Approved, string? Reason);
