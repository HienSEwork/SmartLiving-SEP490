namespace SmartLiving.Domain.Entities;

/// <summary>Three levels are used: Medium (shown as "Bình thường"), High and Urgent.</summary>
public static class MaintenancePriority
{
    /// <summary>Only on requests from before the levels were reduced to three; it counts as <see cref="Medium"/>.</summary>
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
    public const string Urgent = "Urgent";

    /// <summary>The levels a person can choose.</summary>
    public static readonly IReadOnlyList<string> Choices = [Medium, High, Urgent];

    /// <summary>The same level for people: an old Low request is a normal (Medium) one.</summary>
    public static bool Same(string first, string second) => Rank(first) == Rank(second);

    /// <summary>Sort weight: Urgent first.</summary>
    public static int Rank(string priority) => priority switch
    {
        Urgent => 0,
        High => 1,
        _ => 2,
    };
}

/// <summary>
/// Request life cycle (BR-31, BR-32, BR-34): Pending → Assigned → Accepted → InProgress → Completed → Closed.
/// Pending → Cancelled by the resident; cancelling an assignment returns the request to Pending.
/// </summary>
public static class MaintenanceRequestStatus
{
    public const string Pending = "Pending";
    public const string Assigned = "Assigned";
    public const string Accepted = "Accepted";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Closed = "Closed";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = [Pending, Assigned, Accepted, InProgress, Completed, Closed, Rejected, Cancelled];

    /// <summary>A technician is working on the request (an active assignment exists).</summary>
    public static bool IsAssigned(string status) => status is Assigned or Accepted or InProgress;
}

/// <summary>Issue submitted by a resident against an occupied room (FE-10).</summary>
public sealed class MaintenanceRequest
{
    public Guid Id { get; private set; }
    public string RequestNo { get; private set; } = string.Empty;
    public Guid RoomId { get; private set; }
    public Guid ResidentId { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Priority { get; private set; } = MaintenancePriority.Medium;
    public string Status { get; private set; } = MaintenanceRequestStatus.Pending;
    /// <summary>Highest urgent level (High, Urgent) the owner was already alerted about; null when never.</summary>
    public string? AlertedPriority { get; private set; }
    public DateTime? PreferredTime { get; private set; }
    public string? RejectReason { get; private set; }
    public string? CancelReason { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private MaintenanceRequest() { }

    public MaintenanceRequest(Guid id, string requestNo, Guid roomId, Guid residentId, string category, string title,
        string description, string priority, DateTime? preferredTime, DateTime now)
    {
        Id = id; RequestNo = requestNo; RoomId = roomId; ResidentId = residentId; Category = category; Title = title;
        Description = description; Priority = priority; PreferredTime = preferredTime; CreatedAt = now; UpdatedAt = now;
    }

    /// <summary>UC-48: content can change only while Pending (checked by the caller).</summary>
    public void UpdateContent(string category, string title, string description, string priority, DateTime? preferredTime, DateTime now)
    {
        Category = category; Title = title; Description = description; Priority = priority; PreferredTime = preferredTime;
        UpdatedAt = now;
    }

    public void Cancel(string? reason, DateTime now)
    {
        Status = MaintenanceRequestStatus.Cancelled;
        CancelReason = reason;
        UpdatedAt = now;
    }

    public void ChangeStatus(string status, DateTime now)
    {
        Status = status;
        UpdatedAt = now;
    }

    /// <summary>
    /// Something that belongs to the request changed (quote, cost answer): saving updates this row too, so its RowVersion
    /// refuses a second change made from the same old data.
    /// </summary>
    public void Touch(DateTime now) => UpdatedAt = now;

    public void Complete(DateTime now)
    {
        Status = MaintenanceRequestStatus.Completed;
        CompletedAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// The technician could not repair: the issue is still there, so the request waits for another technician (history,
    /// photos and timeline are kept on the same record).
    /// </summary>
    public void ReturnToPending(DateTime now)
    {
        Status = MaintenanceRequestStatus.Pending;
        UpdatedAt = now;
    }

    /// <summary>The owner turns down a request that is not theirs to handle (duplicate, not a fault, not their duty).</summary>
    public void Reject(string reason, DateTime now)
    {
        Status = MaintenanceRequestStatus.Rejected;
        CancelReason = reason;
        UpdatedAt = now;
    }

    /// <summary>The owner corrects the priority the resident chose.</summary>
    public void ChangePriority(string priority, DateTime now)
    {
        Priority = priority;
        UpdatedAt = now;
    }

    /// <summary>
    /// True when the owner has to be alerted about the current priority: High or Urgent, and above every level already
    /// alerted. The level is remembered, so lowering and raising the priority again does not repeat the alert.
    /// </summary>
    public bool TakeUrgentAlert()
    {
        var rank = MaintenancePriority.Rank(Priority);
        if (rank > MaintenancePriority.Rank(MaintenancePriority.High)
            || (AlertedPriority is not null && MaintenancePriority.Rank(AlertedPriority) <= rank))
        {
            return false;
        }
        AlertedPriority = Priority;
        return true;
    }

    /// <summary>BR-37: the owner's cost assessment closes the record.</summary>
    public void Close(DateTime now)
    {
        Status = MaintenanceRequestStatus.Closed;
        ClosedAt = now;
        UpdatedAt = now;
    }
}
