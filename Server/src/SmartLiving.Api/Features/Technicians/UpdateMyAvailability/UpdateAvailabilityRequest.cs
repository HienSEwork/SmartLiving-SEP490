namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-68. Available, Busy or Off.</summary>
public sealed record UpdateAvailabilityRequest(string? Availability);
