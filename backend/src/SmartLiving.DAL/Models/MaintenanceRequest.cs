namespace SmartLiving.DAL.Models;

public static class MaintenancePriority
{
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
    public const string Urgent = "Urgent";
}

public static class MaintenanceRequestStatus
{
    public const string Pending = "Pending";
    public const string Assigned = "Assigned";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Closed = "Closed";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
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
}
