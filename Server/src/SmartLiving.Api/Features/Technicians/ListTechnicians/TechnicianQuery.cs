namespace SmartLiving.Api.Features.Technicians;

/// <summary>UC-66 filter.</summary>
public sealed record TechnicianQuery(string? Search, string? Specialty, string? Status, string? Availability);
