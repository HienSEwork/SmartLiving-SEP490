namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-69. Reactivation (Active) requires the reviewed <see cref="Phone"/> and <see cref="Specialty"/>.</summary>
public sealed record ChangeTechnicianStatusRequest(string? Status, string? Phone, string? Specialty);
