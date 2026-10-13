using SmartLiving.Api.Features.Maintenance;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 read model. <see cref="OpenTaskCount"/> counts active (incomplete) assignments.</summary>
public sealed record TechnicianResponse(
    Guid Id, string FullName, string Phone, string Specialty, decimal? Rating, string Availability, string Status,
    Guid? UserId, int OpenTaskCount, DateTime CreatedAt, DateTime UpdatedAt);

/// <summary>UC-66 details: the technician and the assignments still open.</summary>
public sealed record TechnicianDetailResponse(TechnicianResponse Technician, IReadOnlyList<MaintenanceTaskSummaryResponse> OpenAssignments);

/// <summary>UC-65. <see cref="UserEmail"/> optionally links an existing account that already has the Technician role (BR-16).</summary>
public sealed record CreateTechnicianRequest(string? FullName, string? Phone, string? Specialty, string? UserEmail);

/// <summary>UC-67 operational fields.</summary>
public sealed record UpdateTechnicianRequest(string? FullName, string? Phone, string? Specialty);

/// <summary>UC-68. Available, Busy or Off.</summary>
public sealed record UpdateAvailabilityRequest(string? Availability);

/// <summary>UC-69. Reactivation (Active) requires the reviewed <see cref="Phone"/> and <see cref="Specialty"/>.</summary>
public sealed record ChangeTechnicianStatusRequest(string? Status, string? Phone, string? Specialty);

/// <summary>UC-66 filter.</summary>
public sealed record TechnicianQuery(string? Search, string? Specialty, string? Status, string? Availability);
