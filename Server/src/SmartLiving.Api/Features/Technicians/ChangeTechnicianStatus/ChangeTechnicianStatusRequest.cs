namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-69: Active or Inactive. The profile is the technician's own, so reactivation needs nothing else.</summary>
public sealed record ChangeTechnicianStatusRequest(string? Status);
