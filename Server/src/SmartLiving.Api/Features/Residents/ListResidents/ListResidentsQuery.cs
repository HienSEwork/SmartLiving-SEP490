namespace SmartLiving.Api.Features.Residents;

/// <summary>UC-22 filters: <see cref="Search"/> matches name, phone or identity number; <see cref="Status"/> Active / Inactive.</summary>
public sealed record ListResidentsQuery(string? Search = null, string? Status = null);
