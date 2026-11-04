namespace SmartLiving.Api.Features.Technicians;

/// <summary>Whether the technician can sign in: linked, invited (link pending), invitation expired, or no account at all.</summary>
public static class TechnicianAccountStatus
{
    public const string Linked = "Linked";
    public const string Invited = "Invited";
    public const string InvitationExpired = "InvitationExpired";
    public const string None = "None";
}

/// <summary>
/// FE-14 read model. <see cref="OpenTaskCount"/> counts active (incomplete) assignments. <see cref="AccountStatus"/> is one of
/// <see cref="TechnicianAccountStatus"/>; <see cref="InvitedEmail"/> and <see cref="InvitationExpiresAt"/> describe the pending invitation.
/// </summary>
public sealed record TechnicianResponse(
    Guid Id, string FullName, string Phone, string Specialty, decimal? Rating, string Availability, string Status,
    Guid? UserId, int OpenTaskCount, DateTime CreatedAt, DateTime UpdatedAt, string AccountStatus, string? InvitedEmail,
    DateTime? InvitationExpiresAt);

/// <summary>UC-66 details: the technician and the assignments still open.</summary>
public sealed record TechnicianDetailResponse(TechnicianResponse Technician, IReadOnlyList<TechnicianAssignmentResponse> OpenAssignments);

/// <summary>An open assignment of the technician (same shape as the technician's own task list).</summary>
public sealed record TechnicianAssignmentResponse(
    Guid Id, Guid AssignmentId, string AssignmentStatus, Guid RequestId, string RequestNo, string Category, string Title,
    string Priority, string Progress, string RequestStatus, string RoomCode, string MiniHouseName, string Address,
    DateTime AssignedAt, DateTime? ScheduledAt, DateTime? CompletedAt);
