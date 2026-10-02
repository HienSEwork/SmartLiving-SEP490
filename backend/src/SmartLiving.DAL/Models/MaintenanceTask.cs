namespace SmartLiving.DAL.Models;

public static class TaskProgress
{
    public const string Accepted = "Accepted";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
}

/// <summary>Technician's work record for an assignment (FE-12).</summary>
public sealed class MaintenanceTask
{
    public Guid Id { get; private set; }
    public Guid AssignmentId { get; private set; }
    public string Progress { get; private set; } = TaskProgress.Accepted;
    public string? Note { get; private set; }
    public string? Result { get; private set; }
    public decimal? MaterialCost { get; private set; }
    public decimal? LaborCost { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private MaintenanceTask() { }

    public MaintenanceTask(Guid id, Guid assignmentId, DateTime now)
    {
        Id = id; AssignmentId = assignmentId; CreatedAt = now; UpdatedAt = now;
    }
}
