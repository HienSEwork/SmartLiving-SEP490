namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-65: only the technician's email; the technician enters the rest of their profile themselves.</summary>
public sealed record CreateTechnicianRequest(string? Email);
