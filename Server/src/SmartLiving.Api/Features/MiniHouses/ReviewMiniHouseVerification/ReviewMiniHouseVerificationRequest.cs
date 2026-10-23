namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>Administrator decision; <see cref="Reason"/> is required when rejecting.</summary>
public sealed record ReviewMiniHouseVerificationRequest(bool Approved, string? Reason);
