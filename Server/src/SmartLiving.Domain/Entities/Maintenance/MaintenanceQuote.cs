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
/// Resident's agreement to pay part of an approved quote before the repair (BR-38):
/// NotNeeded (the resident pays nothing, or quotes approved before this rule) · Pending (waiting for the resident; the
/// technician may not start) · Agreed · Disagreed (the owner revises the split once or decides) · OwnerDecided (the owner
/// let the repair go ahead without the resident's agreement: urgent work, a second refusal or no answer within
/// <see cref="MaintenanceQuote.ConsentWaitDays"/> days). Without agreement nothing is billed automatically.
/// </summary>
public static class ResidentConsent
{
    public const string NotNeeded = "NotNeeded";
    public const string Pending = "Pending";
    public const string Agreed = "Agreed";
    public const string Disagreed = "Disagreed";
    public const string OwnerDecided = "OwnerDecided";

    public static readonly IReadOnlyList<string> All = [NotNeeded, Pending, Agreed, Disagreed, OwnerDecided];

    /// <summary>The technician has to wait (BR-38).</summary>
    public static bool BlocksWork(string consent) => consent is Pending or Disagreed;
}

/// <summary>
/// Price the technician proposes for an assignment before the repair (materials + labour), approved or rejected by the
/// owner. Agreeing the price before the work avoids disputes after it. At most one pending quote per assignment.
/// When approving, the owner says who pays (<see cref="CostParty"/>); a resident who pays part of it agrees first.
/// </summary>
public sealed class MaintenanceQuote
{
    /// <summary>Days the owner waits for the resident's answer before deciding alone.</summary>
    public const int ConsentWaitDays = 1;

    /// <summary>The owner may change the split once after the resident disagrees.</summary>
    public const int MaxConsentRevisions = 1;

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

    /// <summary>Who pays, set when approved (null on quotes approved before BR-38 or not approved).</summary>
    public string? CostParty { get; private set; }
    public decimal? ResidentShare { get; private set; }
    public string ResidentConsent { get; private set; } = Entities.ResidentConsent.NotNeeded;
    public DateTime? ConsentRequestedAt { get; private set; }
    public string? ResidentNote { get; private set; }
    public DateTime? ResidentRespondedAt { get; private set; }
    public int ConsentRevisions { get; private set; }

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

    /// <summary>
    /// Who pays the approved price. A resident share asks the resident first, unless the owner lets urgent work go ahead
    /// (<paramref name="proceedNow"/>), in which case the resident confirms the cost after the repair.
    /// </summary>
    public void SetCostShare(string costParty, decimal residentShare, bool proceedNow, DateTime now)
    {
        CostParty = costParty;
        ResidentShare = residentShare;
        ResidentNote = null;
        ResidentRespondedAt = null;
        if (residentShare <= 0)
        {
            ResidentConsent = Entities.ResidentConsent.NotNeeded;
            ConsentRequestedAt = null;
        }
        else
        {
            ResidentConsent = proceedNow ? Entities.ResidentConsent.OwnerDecided : Entities.ResidentConsent.Pending;
            ConsentRequestedAt = proceedNow ? null : now;
        }
    }

    /// <summary>The owner changes the split after the resident disagreed (once).</summary>
    public void ReviseCostShare(string costParty, decimal residentShare, DateTime now)
    {
        if (!CanRevise)
        {
            throw new InvalidOperationException("The cost share cannot be revised now.");
        }
        ConsentRevisions++;
        SetCostShare(costParty, residentShare, false, now);
    }

    public bool CanRevise => ResidentConsent == Entities.ResidentConsent.Disagreed && ConsentRevisions < MaxConsentRevisions;

    /// <summary>The resident's answer to a pending request.</summary>
    public void Respond(bool agreed, string? note, DateTime now)
    {
        if (ResidentConsent != Entities.ResidentConsent.Pending)
        {
            throw new InvalidOperationException($"The resident cannot answer while the consent is {ResidentConsent}.");
        }
        ResidentConsent = agreed ? Entities.ResidentConsent.Agreed : Entities.ResidentConsent.Disagreed;
        ResidentNote = note;
        ResidentRespondedAt = now;
    }

    /// <summary>The owner may go ahead alone after a refusal, or once the resident has not answered in time.</summary>
    public bool CanOwnerDecide(DateTime now) =>
        ResidentConsent == Entities.ResidentConsent.Disagreed
        || (ResidentConsent == Entities.ResidentConsent.Pending && ConsentRequestedAt is { } asked && now >= asked.AddDays(ConsentWaitDays));

    public void OwnerDecides(DateTime now)
    {
        if (!CanOwnerDecide(now))
        {
            throw new InvalidOperationException("The owner cannot decide alone yet.");
        }
        ResidentConsent = Entities.ResidentConsent.OwnerDecided;
    }

    public MaintenanceVisit.ApprovedPrice ToApprovedPrice() => new(ResidentConsent, DecidedAt, ConsentRequestedAt, ResidentRespondedAt);

    /// <summary>The amount the resident agreed to pay, 0 when they did not agree to anything.</summary>
    public decimal AgreedResidentShare => ResidentConsent == Entities.ResidentConsent.Agreed ? ResidentShare ?? 0 : 0;

    /// <summary>The assignment was reassigned or cancelled before the owner decided.</summary>
    public void Cancel(DateTime now)
    {
        Status = QuoteStatus.Cancelled;
        DecidedAt = now;
    }
}
