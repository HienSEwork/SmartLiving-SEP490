namespace SmartLiving.Domain.Entities;

public static class AssignmentStatus
{
    public const string Active = "Active";
    public const string Reassigned = "Reassigned";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";
}

/// <summary>
/// Assignment of a technician to a request (FE-11). At most one active assignment per request.
/// <see cref="QuoteRequired"/>: the owner wants a quote approved before the repair starts; <see cref="CostLimit"/>: the
/// optional amount (VND) the owner expects the repair to stay within. <see cref="DurationMinutes"/>: how long the technician
/// expects the work to take, given when they accept it; null while it waits to be accepted.
/// </summary>
public sealed class MaintenanceAssignment
{
    public const int MinDurationMinutes = 30;
    public const int MaxDurationMinutes = 480;
    /// <summary>Length of work accepted before the technician had to say how long it takes.</summary>
    public const int LegacyDurationMinutes = 120;

    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid TechnicianId { get; private set; }
    public Guid AssignedBy { get; private set; }
    public DateTime AssignedAt { get; private set; }
    public DateTime? ScheduledAt { get; private set; }
    public string? Note { get; private set; }
    public string Status { get; private set; } = AssignmentStatus.Active;
    public bool QuoteRequired { get; private set; }
    public decimal? CostLimit { get; private set; }
    public int? DurationMinutes { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private MaintenanceAssignment() { }

    public MaintenanceAssignment(Guid id, Guid requestId, Guid technicianId, Guid assignedBy, DateTime? scheduledAt,
        string? note, DateTime now, bool quoteRequired = false, decimal? costLimit = null)
    {
        Id = id; RequestId = requestId; TechnicianId = technicianId; AssignedBy = assignedBy; ScheduledAt = scheduledAt;
        Note = note; AssignedAt = now; UpdatedAt = now; QuoteRequired = quoteRequired; CostLimit = costLimit;
    }

    public bool IsActive => Status == AssignmentStatus.Active;

    /// <summary>The technician accepts and says how long the work will take.</summary>
    public void Accept(int durationMinutes, DateTime now)
    {
        DurationMinutes = durationMinutes;
        UpdatedAt = now;
    }

    public void Reschedule(DateTime scheduledAt, DateTime now)
    {
        ScheduledAt = scheduledAt;
        UpdatedAt = now;
    }

    /// <summary>Closes an active assignment as Reassigned, Cancelled or Completed.</summary>
    public void Close(string status, DateTime now)
    {
        Status = status;
        UpdatedAt = now;
    }
}
