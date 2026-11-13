using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Row of a request list (UC-46, UC-50); <see cref="ReportImageCount"/> = photos the resident attached,
/// <see cref="HasPendingQuote"/> = a technician quote waits for the owner's decision (always false for residents),
/// <see cref="ResidentShareDue"/> = the resident's part of the cost not collected or waived yet.
/// </summary>
public sealed record MaintenanceRequestSummaryResponse(
    Guid Id, string RequestNo, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, string ResidentName,
    string Category, string Title, string Priority, string Status, Guid? TechnicianId, string? TechnicianName,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? CompletedAt, int ReportImageCount, bool HasPendingQuote, decimal? ResidentShareDue);

/// <summary>Full request (UC-47, UC-61): report, images, AI diagnosis, assignments, timeline and assessment.</summary>
public sealed record MaintenanceRequestDetailResponse(
    Guid Id, string RequestNo, string Category, string Title, string Description, string Priority, string Status,
    DateTime? PreferredTime, string? CancelReason, DateTime CreatedAt, DateTime UpdatedAt, DateTime? CompletedAt,
    DateTime? ClosedAt, MaintenanceLocationResponse Location, MaintenanceResidentResponse Resident,
    IReadOnlyList<MaintenanceAttachmentResponse> Attachments, AiDiagnosisSummaryResponse? AiDiagnosis,
    MaintenanceAssignmentResponse? CurrentAssignment, IReadOnlyList<MaintenanceAssignmentResponse> Assignments,
    IReadOnlyList<MaintenanceEventResponse> Timeline, MaintenanceAssessmentResponse? Assessment,
    bool CanEdit, bool CanCancel, IReadOnlyList<MaintenanceQuoteResponse> Quotes);

public sealed record MaintenanceLocationResponse(Guid MiniHouseId, string MiniHouseName, Guid RoomId, string RoomCode);

public sealed record MaintenanceResidentResponse(Guid Id, string FullName);

public sealed record MaintenanceAttachmentResponse(
    Guid Id, string Stage, string FileUrl, string ContentType, Guid? EventId, Guid UploadedBy, DateTime UploadedAt);

/// <summary>Advisory AI result the resident attached to the request (BR-45).</summary>
public sealed record AiDiagnosisSummaryResponse(
    Guid Id, string ImageUrl, string? EquipmentType, string? FaultLabel, decimal? Confidence, string? Guidance,
    DateTime CreatedAt);

public sealed record MaintenanceAssignmentResponse(
    Guid Id, Guid TechnicianId, string TechnicianName, string TechnicianPhone, string Specialty, DateTime AssignedAt,
    DateTime? ScheduledAt, string? Note, string Status, DateTime UpdatedAt, Guid? TaskId, string? TaskProgress,
    string? Result, string? FailureReason, decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt,
    DateTime? CompletedAt, bool QuoteRequired, decimal? CostLimit);

/// <summary>
/// Price the technician proposed before the repair and the owner's decision. Visible to the owner, administrators and the
/// technician of the assignment, never to the resident.
/// </summary>
public sealed record MaintenanceQuoteResponse(
    Guid Id, Guid AssignmentId, decimal MaterialCost, decimal LaborCost, decimal TotalCost, string Note, string Status,
    Guid SubmittedBy, string SubmittedByName, DateTime SubmittedAt, Guid? DecidedBy, string? DecidedByName, DateTime? DecidedAt,
    string? DecisionNote);

/// <summary>Timeline entry with its actor (BR-36) and the photos uploaded with it.</summary>
public sealed record MaintenanceEventResponse(
    Guid Id, Guid? AssignmentId, string Action, string? FromStatus, string? ToStatus, string? Note, Guid ActorUserId,
    string ActorName, string ActorRole, DateTime CreatedAt, IReadOnlyList<MaintenanceAttachmentResponse> Attachments);

/// <summary>
/// UC-64 assessment; <see cref="MaterialCost"/> and <see cref="LaborCost"/> are null on records assessed before the breakdown existed.
/// <see cref="ShareStatus"/>: None, Pending, Billed, Collected or Waived (collection of <see cref="ResidentShare"/>);
/// <see cref="MonthlyDueId"/> / <see cref="BilledAt"/> = the monthly due (FE-23) it was added to.
/// </summary>
public sealed record MaintenanceAssessmentResponse(
    Guid Id, string CostParty, decimal? MaterialCost, decimal? LaborCost, decimal TotalCost, decimal ResidentShare, string? Note,
    Guid AssessedBy, DateTime AssessedAt, string ShareStatus, DateTime? SettledAt, string? SettlementNote,
    Guid? MonthlyDueId, DateTime? BilledAt);

/// <summary>Row of a technician's task list (UC-55) and of a technician's open assignments (UC-66).</summary>
public sealed record MaintenanceTaskSummaryResponse(
    Guid Id, Guid AssignmentId, string AssignmentStatus, Guid RequestId, string RequestNo, string Category, string Title,
    string Priority, string Progress, string RequestStatus, string RoomCode, string MiniHouseName, string Address,
    DateTime AssignedAt, DateTime? ScheduledAt, DateTime? CompletedAt, bool HasPendingQuote = false);

/// <summary>Task details for the technician (UC-56): request content, images, AI diagnosis, location and progress notes.</summary>
public sealed record MaintenanceTaskDetailResponse(
    Guid Id, Guid AssignmentId, string AssignmentStatus, string Progress, Guid RequestId, string RequestNo,
    string Category, string Title, string Description, string Priority, string RequestStatus, DateTime? PreferredTime,
    MaintenanceTaskLocationResponse Location, string ResidentName, string? ResidentPhone, DateTime AssignedAt,
    DateTime? ScheduledAt, string? AssignmentNote, string? Note, string? Result, string? FailureReason,
    decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt, DateTime? CompletedAt,
    IReadOnlyList<MaintenanceAttachmentResponse> Attachments, AiDiagnosisSummaryResponse? AiDiagnosis,
    IReadOnlyList<MaintenanceEventResponse> ProgressNotes, bool QuoteRequired, decimal? CostLimit,
    IReadOnlyList<MaintenanceQuoteResponse> Quotes);

public sealed record MaintenanceTaskLocationResponse(
    Guid MiniHouseId, string MiniHouseName, string Address, decimal? Latitude, decimal? Longitude, Guid RoomId,
    string RoomCode, int? Floor);

/// <summary>Row of a maintenance history list (UC-60, UC-62, UC-63) with the outcome of the latest assignment.</summary>
public sealed record MaintenanceHistoryItemResponse(
    Guid Id, string RequestNo, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, string Category,
    string Title, string Description, string Priority, string Status, Guid? TechnicianId, string? TechnicianName,
    string? TaskProgress, string? Result, string? FailureReason, DateTime CreatedAt, DateTime? CompletedAt,
    DateTime? ClosedAt);
