namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-65. <see cref="UserEmail"/> optionally links an existing account that already has the Technician role (BR-16).</summary>
public sealed record CreateTechnicianRequest(string? FullName, string? Phone, string? Specialty, string? UserEmail);
