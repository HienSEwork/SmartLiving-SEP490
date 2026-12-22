namespace SmartLiving.Domain.Entities;

public static class MaintenanceEventAction
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Cancelled = "Cancelled";
    public const string Assigned = "Assigned";
    public const string Reassigned = "Reassigned";
    public const string AssignmentCancelled = "AssignmentCancelled";
    public const string Accepted = "Accepted";
    public const string Progress = "Progress";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
    public const string Assessed = "Assessed";
    public const string QuoteSubmitted = "QuoteSubmitted";
    public const string QuoteApproved = "QuoteApproved";
    public const string QuoteRejected = "QuoteRejected";
    public const string ShareCollected = "ShareCollected";
    public const string ShareWaived = "ShareWaived";
    /// <summary>BR-38: the owner asks the resident to agree to pay part of the cost.</summary>
    public const string ConsentRequested = "ConsentRequested";
    public const string ResidentAgreed = "ResidentAgreed";
    public const string ResidentDisagreed = "ResidentDisagreed";
    /// <summary>The owner went ahead without the resident's agreement (urgent work, a refusal or no answer in time).</summary>
    public const string OwnerDecided = "OwnerDecided";
    /// <summary>The owner turned the request down with a reason.</summary>
    public const string Rejected = "Rejected";
    public const string PriorityChanged = "PriorityChanged";
    /// <summary>The owner moved the appointment; technician, quote and consent stay as they are.</summary>
    public const string Rescheduled = "Rescheduled";

    public static readonly IReadOnlyList<string> All =
        [Created, Updated, Cancelled, Assigned, Reassigned, AssignmentCancelled, Accepted, Progress, Completed, Failed, Assessed,
         QuoteSubmitted, QuoteApproved, QuoteRejected, ShareCollected, ShareWaived, ConsentRequested, ResidentAgreed,
         ResidentDisagreed, OwnerDecided, Rejected, PriorityChanged, Rescheduled];

    /// <summary>Price agreement between owner and technician; hidden from the resident.</summary>
    public static bool IsQuote(string action) => action is QuoteSubmitted or QuoteApproved or QuoteRejected;

    /// <summary>Anything that tells a price: the quote and the resident's answer to their part of it.</summary>
    public static bool IsCost(string action) =>
        IsQuote(action) || action is ConsentRequested or ResidentAgreed or ResidentDisagreed or OwnerDecided;
}

/// <summary>Append-only timeline entry of a maintenance request: who did what and when (FE-12 progress notes, FE-13 BR-36).</summary>
public sealed class MaintenanceEvent
{
    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid? AssignmentId { get; private set; }
    public string Action { get; private set; } = MaintenanceEventAction.Created;
    public string? FromStatus { get; private set; }
    public string? ToStatus { get; private set; }
    public string? Note { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private MaintenanceEvent() { }

    public MaintenanceEvent(Guid id, Guid requestId, Guid? assignmentId, string action, string? fromStatus, string? toStatus,
        string? note, Guid actorUserId, DateTime now)
    {
        Id = id; RequestId = requestId; AssignmentId = assignmentId; Action = action; FromStatus = fromStatus;
        ToStatus = toStatus; Note = note; ActorUserId = actorUserId; CreatedAt = now;
    }
}
