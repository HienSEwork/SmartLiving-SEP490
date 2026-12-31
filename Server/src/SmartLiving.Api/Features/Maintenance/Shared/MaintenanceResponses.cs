using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Row of a request list (UC-46, UC-50); <see cref="ReportImageCount"/> = photos the resident attached,
/// <see cref="HasPendingQuote"/> = a technician quote waits for the owner's decision (always false for residents),
/// <see cref="ResidentShareDue"/> = the resident's part of the cost not collected or waived yet,
/// <see cref="CostConsent"/> = BR-38 WaitingResident / ResidentDisagreed / Unagreed, or null,
/// <see cref="NeedsRepairDate"/> = the price is settled after the appointment, so the owner has to set the repair date,
/// <see cref="CanAnswerCost"/> = residents only: the caller answers the cost (the room head, or the reporter without one),
/// <see cref="ShareDebtorName"/> = who owes <see cref="ResidentShareDue"/>, which need not be the reporter (null for residents).
/// </summary>
public sealed record MaintenanceRequestSummaryResponse(
    Guid Id, string RequestNo, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, string ResidentName,
    string Category, string Title, string Priority, string Status, Guid? TechnicianId, string? TechnicianName,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? CompletedAt, int ReportImageCount, bool HasPendingQuote, decimal? ResidentShareDue,
    string? CostConsent = null, bool ScheduleConflict = false, bool NeedsRepairDate = false,
    bool CanAnswerCost = false, string? ShareDebtorName = null);

/// <summary>
/// Full request (UC-47, UC-61): report, images, AI diagnosis, assignments, timeline and assessment.
/// <see cref="CanChangePriority"/> = the resident may still edit the priority (the owner has not set it).
/// <see cref="CanAnswerCost"/> = the caller answers the cost the residents are asked to pay: the room head (holder of the
/// room's running contract who lives there), or the reporter when the room has none. <see cref="CostPayerName"/> = that room
/// head, so a roommate who reported sees who is asked; null when the room has none. <see cref="CostPayerChanged"/> = owner and
/// admin: someone else agreed to the cost of the completed work, so the present room head has to confirm the share first.
/// </summary>
public sealed record MaintenanceRequestDetailResponse(
    Guid Id, string RequestNo, string Category, string Title, string Description, string Priority, string Status,
    DateTime? PreferredTime, string? CancelReason, DateTime CreatedAt, DateTime UpdatedAt, DateTime? CompletedAt,
    DateTime? ClosedAt, MaintenanceLocationResponse Location, MaintenanceResidentResponse Resident,
    IReadOnlyList<MaintenanceAttachmentResponse> Attachments, AiDiagnosisSummaryResponse? AiDiagnosis,
    MaintenanceAssignmentResponse? CurrentAssignment, IReadOnlyList<MaintenanceAssignmentResponse> Assignments,
    IReadOnlyList<MaintenanceEventResponse> Timeline, MaintenanceAssessmentResponse? Assessment,
    bool CanEdit, bool CanCancel, IReadOnlyList<MaintenanceQuoteResponse> Quotes, bool CanChangePriority,
    MaintenanceOwnerResponse? Owner, bool CanAnswerCost = false, string? CostPayerName = null, bool CostPayerChanged = false);

public sealed record MaintenanceLocationResponse(Guid MiniHouseId, string MiniHouseName, Guid RoomId, string RoomCode);

/// <summary><see cref="Phone"/> is for the owner and administrators, to agree on a time.</summary>
public sealed record MaintenanceResidentResponse(Guid Id, string FullName, string? Phone);

/// <summary>Whom to call to move an appointment; null for the owner.</summary>
public sealed record MaintenanceOwnerResponse(string FullName, string? Phone);

public sealed record MaintenanceAttachmentResponse(
    Guid Id, string Stage, string FileUrl, string ContentType, Guid? EventId, Guid UploadedBy, DateTime UploadedAt);

/// <summary>Advisory AI result the resident attached to the request (BR-45).</summary>
public sealed record AiDiagnosisSummaryResponse(
    Guid Id, string ImageUrl, string? EquipmentType, string? FaultLabel, decimal? Confidence, string? Guidance,
    DateTime CreatedAt);

/// <summary><see cref="VisitPurpose"/>: what the appointment is for, Inspection (a quote comes first) or Repair.</summary>
public sealed record MaintenanceAssignmentResponse(
    Guid Id, Guid TechnicianId, string TechnicianName, string TechnicianPhone, string Specialty, DateTime AssignedAt,
    DateTime? ScheduledAt, string? Note, string Status, DateTime UpdatedAt, Guid? TaskId, string? TaskProgress,
    string? Result, string? FailureReason, decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt,
    DateTime? CompletedAt, bool QuoteRequired, decimal? CostLimit, string? FailureCode, int? DurationMinutes, bool ScheduleConflict = false,
    string VisitPurpose = MaintenanceVisit.Repair, bool NeedsRepairDate = false);

/// <summary>
/// Price the technician proposed before the repair and the owner's decision. Visible to the owner, administrators and the
/// technician of the assignment. The resident sees only the quotes they were asked to agree to pay part of (BR-38):
/// <see cref="ResidentConsent"/> NotNeeded, Pending, Agreed, Disagreed or OwnerDecided.
/// </summary>
public sealed record MaintenanceQuoteResponse(
    Guid Id, Guid AssignmentId, decimal MaterialCost, decimal LaborCost, decimal TotalCost, string Note, string Status,
    Guid SubmittedBy, string SubmittedByName, DateTime SubmittedAt, Guid? DecidedBy, string? DecidedByName, DateTime? DecidedAt,
    string? DecisionNote, string? CostParty, decimal? ResidentShare, string ResidentConsent, DateTime? ConsentRequestedAt,
    string? ResidentNote, DateTime? ResidentRespondedAt, int ConsentRevisions);

/// <summary>Timeline entry with its actor (BR-36) and the photos uploaded with it.</summary>
public sealed record MaintenanceEventResponse(
    Guid Id, Guid? AssignmentId, string Action, string? FromStatus, string? ToStatus, string? Note, Guid ActorUserId,
    string ActorName, string ActorRole, DateTime CreatedAt, IReadOnlyList<MaintenanceAttachmentResponse> Attachments);

/// <summary>
/// UC-64 assessment; <see cref="MaterialCost"/> and <see cref="LaborCost"/> are null on records assessed before the breakdown existed.
/// <see cref="ShareStatus"/>: None, Pending, Billed, Collected, Waived, or (BR-38) Awaiting / Disputed / Unagreed;
/// <see cref="MonthlyDueId"/> / <see cref="BilledAt"/> = the monthly due (FE-23) it was added to.
/// </summary>
public sealed record MaintenanceAssessmentResponse(
    Guid Id, string CostParty, decimal? MaterialCost, decimal? LaborCost, decimal TotalCost, decimal ResidentShare, string? Note,
    Guid AssessedBy, DateTime AssessedAt, string ShareStatus, DateTime? SettledAt, string? SettlementNote,
    Guid? MonthlyDueId, DateTime? BilledAt, string? ResidentNote, DateTime? ResidentRespondedAt, int Revisions);

/// <summary>Row of a technician's task list (UC-55) and of a technician's open assignments (UC-66).</summary>
public sealed record MaintenanceTaskSummaryResponse(
    Guid Id, Guid AssignmentId, string AssignmentStatus, Guid RequestId, string RequestNo, string Category, string Title,
    string Priority, string Progress, string RequestStatus, string RoomCode, string MiniHouseName, string Address,
    DateTime AssignedAt, DateTime? ScheduledAt, DateTime? CompletedAt, bool HasPendingQuote = false,
    bool AwaitingResident = false, bool ScheduleConflict = false, bool NeedsQuote = false,
    string VisitPurpose = MaintenanceVisit.Repair, bool NeedsRepairDate = false);

/// <summary>Task details for the technician (UC-56): request content, images, AI diagnosis, location and progress notes.</summary>
public sealed record MaintenanceTaskDetailResponse(
    Guid Id, Guid AssignmentId, string AssignmentStatus, string Progress, Guid RequestId, string RequestNo,
    string Category, string Title, string Description, string Priority, string RequestStatus, DateTime? PreferredTime,
    MaintenanceTaskLocationResponse Location, string ResidentName, string? ResidentPhone, DateTime AssignedAt,
    DateTime? ScheduledAt, string? AssignmentNote, string? Note, string? Result, string? FailureReason,
    decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt, DateTime? CompletedAt,
    IReadOnlyList<MaintenanceAttachmentResponse> Attachments, AiDiagnosisSummaryResponse? AiDiagnosis,
    IReadOnlyList<MaintenanceEventResponse> ProgressNotes, bool QuoteRequired, decimal? CostLimit,
    IReadOnlyList<MaintenanceQuoteResponse> Quotes, IReadOnlyList<PreviousRepairResponse> PreviousRepairs, int? DurationMinutes,
    string VisitPurpose, bool NeedsRepairDate, string OwnerName, string? OwnerPhone);

/// <summary>
/// An earlier visit of the same request that did not fix it, so the next technician knows what was checked and what to bring.
/// Prices and the phone of the earlier technician are left out. <see cref="FailureCode"/> is null on older reports.
/// </summary>
public sealed record PreviousRepairResponse(
    string TechnicianName, string Specialty, DateTime? CompletedAt, string? FailureCode, string? FailureReason, string? Result,
    IReadOnlyList<MaintenanceAttachmentResponse> Attachments);

public sealed record MaintenanceTaskLocationResponse(
    Guid MiniHouseId, string MiniHouseName, string Address, decimal? Latitude, decimal? Longitude, Guid RoomId,
    string RoomCode, int? Floor);

/// <summary>Row of a maintenance history list (UC-60, UC-62, UC-63) with the outcome of the latest assignment.</summary>
public sealed record MaintenanceHistoryItemResponse(
    Guid Id, string RequestNo, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, string Category,
    string Title, string Description, string Priority, string Status, Guid? TechnicianId, string? TechnicianName,
    string? TaskProgress, string? Result, string? FailureReason, DateTime CreatedAt, DateTime? CompletedAt,
    DateTime? ClosedAt);
