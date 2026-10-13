using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Signed-in user performing a maintenance action (id from the <c>sub</c> claim, role from the <c>role</c> claim).</summary>
public sealed record MaintenanceActor(Guid UserId, string Role);

/// <summary>Image uploaded with a request, a progress update or a completion report. The caller owns <see cref="Content"/>.</summary>
public sealed record UploadedFile(string FileName, string ContentType, long Length, Stream Content);

/// <summary>UC-45. <see cref="RoomId"/> may be omitted when the resident occupies exactly one room.</summary>
public sealed record CreateMaintenanceRequest(
    Guid? RoomId, string? Category, string? Title, string? Description, string? Priority, DateTime? PreferredTime,
    Guid? AiDiagnosisId);

/// <summary>UC-48. Every field is replaced.</summary>
public sealed record UpdateMaintenanceRequest(
    string? Category, string? Title, string? Description, string? Priority, DateTime? PreferredTime);

/// <summary>UC-49 / UC-54.</summary>
public sealed record CancelMaintenanceRequest(string? Reason);

/// <summary>UC-46 filter.</summary>
public sealed record MaintenanceRequestQuery(string? Status, string? Priority);

/// <summary>UC-50 filter and sort. <see cref="SortBy"/>: <c>priority</c> (default) or <c>createdAt</c>; <see cref="SortDirection"/>: <c>asc</c> or <c>desc</c>.</summary>
public sealed record MaintenanceBoardQuery(Guid? MiniHouseId, string? Priority, string? SortBy, string? SortDirection);

/// <summary>UC-52.</summary>
public sealed record AssignTechnicianRequest(Guid? TechnicianId, DateTime? ScheduledAt, string? Note);

/// <summary>UC-53.</summary>
public sealed record ReassignTechnicianRequest(Guid? TechnicianId, DateTime? ScheduledAt, string? Note, string? Reason);

/// <summary>UC-55 filter. <see cref="Status"/> is a task progress value.</summary>
public sealed record MaintenanceTaskQuery(string? Status, string? Priority);

/// <summary>UC-58.</summary>
public sealed record TaskProgressRequest(string? Note);

/// <summary>UC-59. <see cref="Outcome"/>: <c>Success</c> or <c>Failed</c>; a failed outcome needs <see cref="FailureReason"/>.</summary>
public sealed record CompleteTaskRequest(
    string? Outcome, string? Result, string? FailureReason, decimal? MaterialCost, decimal? LaborCost);

/// <summary>UC-60 filter. <see cref="From"/> and <see cref="To"/> are inclusive creation dates.</summary>
public sealed record MaintenanceHistoryQuery(
    Guid? MiniHouseId, Guid? RoomId, Guid? TechnicianId, string? Status, DateOnly? From, DateOnly? To);

/// <summary>UC-64. <see cref="CostParty"/>: Owner, Resident or Shared. <see cref="ResidentShare"/> is required only for Shared.</summary>
public sealed record RecordAssessmentRequest(string? CostParty, decimal? Amount, decimal? ResidentShare, string? Note);
