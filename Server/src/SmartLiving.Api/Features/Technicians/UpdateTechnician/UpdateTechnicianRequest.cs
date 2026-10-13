namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-67 operational fields.</summary>
public sealed record UpdateTechnicianRequest(string? FullName, string? Phone, string? Specialty);
