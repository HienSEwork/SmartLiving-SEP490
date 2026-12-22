namespace SmartLiving.Domain.Entities;

/// <summary>Task life cycle (BR-34): Assigned → Accepted → InProgress → Completed | Failed; Cancelled when the assignment ends early.</summary>
public static class TaskProgress
{
    public const string Assigned = "Assigned";
    public const string Accepted = "Accepted";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = [Assigned, Accepted, InProgress, Completed, Failed, Cancelled];

    public static bool IsFinished(string progress) => progress is Completed or Failed or Cancelled;
}

/// <summary>Technician's work record for an assignment (FE-12).</summary>
public sealed class MaintenanceTask
{
    public Guid Id { get; private set; }
    public Guid AssignmentId { get; private set; }
    public string Progress { get; private set; } = TaskProgress.Assigned;
    public string? Note { get; private set; }
    public string? Result { get; private set; }
    /// <summary>Readable reason with its detail; <see cref="FailureCode"/> is the choice behind it (null on older reports).</summary>
    public string? FailureReason { get; private set; }
    public string? FailureCode { get; private set; }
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

    public void Accept(DateTime now)
    {
        Progress = TaskProgress.Accepted;
        UpdatedAt = now;
    }

    /// <summary>UC-58: keeps the latest note; the first progress update starts the work.</summary>
    public void RecordProgress(string note, DateTime now)
    {
        if (Progress == TaskProgress.Accepted)
        {
            Progress = TaskProgress.InProgress;
            StartedAt ??= now;
        }
        Note = note;
        UpdatedAt = now;
    }

    /// <summary>
    /// UC-59: <paramref name="failureReason"/> and <paramref name="failureCode"/> are set only for a failed outcome. The technician reports no amount: the price
    /// is agreed beforehand in a quote and finalised by the owner on the assessment (BR-37). <see cref="MaterialCost"/> and
    /// <see cref="LaborCost"/> are kept only for records created before that rule.
    /// </summary>
    public void Finish(bool succeeded, string? result, string? failureReason, string? failureCode, DateTime now)
    {
        Progress = succeeded ? TaskProgress.Completed : TaskProgress.Failed;
        Result = result;
        FailureReason = succeeded ? null : failureReason;
        FailureCode = succeeded ? null : failureCode;
        StartedAt ??= now;
        CompletedAt = now;
        UpdatedAt = now;
    }

    public void Cancel(DateTime now)
    {
        Progress = TaskProgress.Cancelled;
        UpdatedAt = now;
    }
}
