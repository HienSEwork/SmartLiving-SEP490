namespace SmartLiving.Domain.Entities;

/// <summary>Quote life cycle: Pending → Approved | Rejected; Cancelled when its assignment ends before a decision.</summary>
public static class QuoteStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = [Pending, Approved, Rejected, Cancelled];
}

/// <summary>
/// Price the technician proposes for an assignment before the repair (materials + labour), approved or rejected by the
/// owner. Agreeing the price before the work avoids disputes after it. At most one pending quote per assignment.
/// </summary>
public sealed class MaintenanceQuote
{
    public Guid Id { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid RequestId { get; private set; }
    public decimal MaterialCost { get; private set; }
    public decimal LaborCost { get; private set; }
    public decimal TotalCost { get; private set; }
    public string Note { get; private set; } = string.Empty;
    public string Status { get; private set; } = QuoteStatus.Pending;
    public Guid SubmittedBy { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? DecisionNote { get; private set; }

    private MaintenanceQuote() { }

    public MaintenanceQuote(Guid id, Guid assignmentId, Guid requestId, decimal materialCost, decimal laborCost, string note,
        Guid submittedBy, DateTime now)
    {
        Id = id; AssignmentId = assignmentId; RequestId = requestId; MaterialCost = materialCost; LaborCost = laborCost;
        TotalCost = materialCost + laborCost; Note = note; SubmittedBy = submittedBy; SubmittedAt = now;
    }

    public bool IsPending => Status == QuoteStatus.Pending;

    /// <summary>The owner's decision on a pending quote (checked by the caller).</summary>
    public void Decide(bool approved, string? note, Guid decidedBy, DateTime now)
    {
        Status = approved ? QuoteStatus.Approved : QuoteStatus.Rejected;
        DecisionNote = note;
        DecidedBy = decidedBy;
        DecidedAt = now;
    }

    /// <summary>The assignment was reassigned or cancelled before the owner decided.</summary>
    public void Cancel(DateTime now)
    {
        Status = QuoteStatus.Cancelled;
        DecidedAt = now;
    }
}
