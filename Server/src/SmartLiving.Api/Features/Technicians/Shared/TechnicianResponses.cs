namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 read model. <see cref="OpenTaskCount"/> counts active (incomplete) assignments.</summary>
public sealed record TechnicianResponse(
    Guid Id, string FullName, string Phone, string Specialty, decimal? Rating, string Availability, string Status,
    Guid? UserId, int OpenTaskCount, DateTime CreatedAt, DateTime UpdatedAt);

/// <summary>UC-66 details: the technician and the assignments still open.</summary>
public sealed record TechnicianDetailResponse(TechnicianResponse Technician, IReadOnlyList<TechnicianAssignmentResponse> OpenAssignments);

/// <summary>An open assignment of the technician (same shape as the technician's own task list).</summary>
public sealed record TechnicianAssignmentResponse(
    Guid Id, Guid AssignmentId, string AssignmentStatus, Guid RequestId, string RequestNo, string Category, string Title,
    string Priority, string Progress, string RequestStatus, string RoomCode, string MiniHouseName, string Address,
    DateTime AssignedAt, DateTime? ScheduledAt, DateTime? CompletedAt);
