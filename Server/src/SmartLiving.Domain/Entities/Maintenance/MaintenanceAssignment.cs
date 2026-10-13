namespace SmartLiving.Domain.Entities;

public static class AssignmentStatus
{
    public const string Active = "Active";
    public const string Reassigned = "Reassigned";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";
}

/// <summary>Assignment of a technician to a request (FE-11). At most one active assignment per request.</summary>
public sealed class MaintenanceAssignment
{
    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid TechnicianId { get; private set; }
    public Guid AssignedBy { get; private set; }
    public DateTime AssignedAt { get; private set; }
    public DateTime? ScheduledAt { get; private set; }
    public string? Note { get; private set; }
    public string Status { get; private set; } = AssignmentStatus.Active;
    public DateTime UpdatedAt { get; private set; }

    private MaintenanceAssignment() { }

    public MaintenanceAssignment(Guid id, Guid requestId, Guid technicianId, Guid assignedBy, DateTime? scheduledAt,
        string? note, DateTime now)
    {
        Id = id; RequestId = requestId; TechnicianId = technicianId; AssignedBy = assignedBy; ScheduledAt = scheduledAt;
        Note = note; AssignedAt = now; UpdatedAt = now;
    }

    public bool IsActive => Status == AssignmentStatus.Active;

    /// <summary>Closes an active assignment as Reassigned, Cancelled or Completed.</summary>
    public void Close(string status, DateTime now)
    {
        Status = status;
        UpdatedAt = now;
    }
}
