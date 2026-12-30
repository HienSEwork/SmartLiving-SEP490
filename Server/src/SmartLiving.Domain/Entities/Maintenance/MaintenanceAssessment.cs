namespace SmartLiving.Domain.Entities;

public static class CostParty
{
    public const string Owner = "Owner";
    public const string Resident = "Resident";
    public const string Shared = "Shared";
}

/// <summary>
/// Collection of the resident's part of the cost: None when the resident pays nothing, otherwise Pending until it is
/// added to the resident's next monthly due (Billed, FE-23) or the owner records that it was collected or waives it.
/// A billed share becomes Collected when that due is paid in full, and Pending again when the due is deleted.
/// BR-38: a share above what the resident agreed before the repair waits for the resident (Awaiting) and the request stays
/// Completed; a refusal makes it Disputed (the owner re-assesses once or closes). Closed without the resident's agreement it
/// is Unagreed: never billed automatically, the owner records that it was collected or waives it.
/// </summary>
public static class ResidentShareStatus
{
    public const string None = "None";
    public const string Pending = "Pending";
    public const string Billed = "Billed";
    public const string Collected = "Collected";
    public const string Waived = "Waived";
    public const string Awaiting = "Awaiting";
    public const string Disputed = "Disputed";
    public const string Unagreed = "Unagreed";

    public static readonly IReadOnlyList<string> All = [None, Pending, Billed, Collected, Waived, Awaiting, Disputed, Unagreed];

    /// <summary>Waiting for the resident or for the owner's answer to a refusal: the request is not closed yet.</summary>
    public static bool IsOpen(string status) => status is Awaiting or Disputed;
}

/// <summary>
/// Owner's cost-responsibility assessment after a request is completed (FE-13, BR-37). One per request.
/// <see cref="TotalCost"/> = <see cref="MaterialCost"/> + <see cref="LaborCost"/> as approved by the owner; both are null
/// on assessments recorded before the breakdown existed.
/// </summary>
public sealed class MaintenanceAssessment
{
    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    public string CostParty { get; private set; } = Entities.CostParty.Owner;
    public decimal? MaterialCost { get; private set; }
    public decimal? LaborCost { get; private set; }
    public decimal TotalCost { get; private set; }
    public decimal ResidentShare { get; private set; }
    public string? Note { get; private set; }
    public Guid AssessedBy { get; private set; }
    public DateTime AssessedAt { get; private set; }
    public string ShareStatus { get; private set; } = ResidentShareStatus.None;
    public Guid? SettledBy { get; private set; }
    public DateTime? SettledAt { get; private set; }
    public string? SettlementNote { get; private set; }
    /// <summary>The monthly due the share was added to (FE-23), while it is Billed or after that due was paid.</summary>
    public Guid? MonthlyDueId { get; private set; }
    public DateTime? BilledAt { get; private set; }
    /// <summary>The resident's answer when the share needed their confirmation (BR-38).</summary>
    public string? ResidentNote { get; private set; }
    public DateTime? ResidentRespondedAt { get; private set; }
    /// <summary>Times the owner re-assessed after a refusal (at most <see cref="MaxRevisions"/>).</summary>
    public int Revisions { get; private set; }
    /// <summary>
    /// The contract the share goes on: the room head's (the holder of the room's running contract who still lives there) when
    /// the cost was set or agreed. Null when the room had none: the owner then collects the share directly.
    /// </summary>
    public Guid? ContractId { get; private set; }

    /// <summary>Days the owner waits for the resident's confirmation before closing alone.</summary>
    public const int ConfirmWaitDays = MaintenanceQuote.ConsentWaitDays;
    public const int MaxRevisions = 1;

    private MaintenanceAssessment() { }

    /// <param name="agreedShare">
    /// What the resident agreed to pay before the repair; a larger share waits for their confirmation. Null when no
    /// confirmation applies.
    /// </param>
    public MaintenanceAssessment(Guid id, Guid requestId, string costParty, decimal materialCost, decimal laborCost,
        decimal residentShare, string? note, Guid assessedBy, DateTime now, decimal? agreedShare = null)
    {
        Id = id; RequestId = requestId;
        Apply(costParty, materialCost, laborCost, residentShare, note, assessedBy, now, agreedShare);
    }

    private void Apply(string costParty, decimal materialCost, decimal laborCost, decimal residentShare, string? note,
        Guid assessedBy, DateTime now, decimal? agreedShare)
    {
        CostParty = costParty; MaterialCost = materialCost; LaborCost = laborCost;
        TotalCost = materialCost + laborCost; ResidentShare = residentShare;
        Note = note; AssessedBy = assessedBy; AssessedAt = now;
        ResidentNote = null; ResidentRespondedAt = null;
        ShareStatus = residentShare <= 0 ? ResidentShareStatus.None
            : agreedShare is { } agreed && residentShare > agreed ? ResidentShareStatus.Awaiting
            : ResidentShareStatus.Pending;
    }

    public bool IsSharePending => ShareStatus == ResidentShareStatus.Pending;

    /// <summary>Whose monthly due the share goes on; set when the cost is assessed and again when it is agreed.</summary>
    public void ChargeTo(Guid? contractId) => ContractId = contractId;

    /// <summary>The request can be closed: nothing waits for the resident or for the owner's answer to a refusal.</summary>
    public bool IsSettledForClosing => !ResidentShareStatus.IsOpen(ShareStatus);

    public bool CanRevise => ShareStatus == ResidentShareStatus.Disputed && Revisions < MaxRevisions;

    /// <summary>The owner re-assesses after the resident disputed the cost (once).</summary>
    public void Revise(string costParty, decimal materialCost, decimal laborCost, decimal residentShare, string? note,
        Guid assessedBy, DateTime now, decimal agreedShare)
    {
        if (!CanRevise)
        {
            throw new InvalidOperationException($"The assessment cannot be revised while it is {ShareStatus}.");
        }
        Revisions++;
        Apply(costParty, materialCost, laborCost, residentShare, note, assessedBy, now, agreedShare);
    }

    /// <summary>The resident confirms (the share becomes billable) or disputes the cost.</summary>
    public void Respond(bool agreed, string? note, DateTime now)
    {
        if (ShareStatus != ResidentShareStatus.Awaiting)
        {
            throw new InvalidOperationException($"The resident cannot answer while the share is {ShareStatus}.");
        }
        ShareStatus = agreed ? ResidentShareStatus.Pending : ResidentShareStatus.Disputed;
        ResidentNote = note;
        ResidentRespondedAt = now;
    }

    /// <summary>The owner may close without the resident after a dispute, or when the resident has not answered in time.</summary>
    public bool CanOwnerClose(DateTime now) =>
        ShareStatus == ResidentShareStatus.Disputed
        || (ShareStatus == ResidentShareStatus.Awaiting && now >= AssessedAt.AddDays(ConfirmWaitDays));

    /// <summary>Closed without agreement: never billed automatically.</summary>
    public void CloseUnagreed(DateTime now)
    {
        if (!CanOwnerClose(now))
        {
            throw new InvalidOperationException("The owner cannot close the assessment alone yet.");
        }
        ShareStatus = ResidentShareStatus.Unagreed;
    }

    /// <summary>Closes the resident's part: collected by the owner, or waived (the owner bears it after all).</summary>
    public void SettleShare(bool collected, string? note, Guid settledBy, DateTime now)
    {
        if (ShareStatus is not (ResidentShareStatus.Pending or ResidentShareStatus.Unagreed))
        {
            throw new InvalidOperationException($"The resident share cannot be settled while it is {ShareStatus}.");
        }
        ShareStatus = collected ? ResidentShareStatus.Collected : ResidentShareStatus.Waived;
        SettlementNote = note; SettledBy = settledBy; SettledAt = now;
    }

    /// <summary>Adds the pending share to a new monthly due of the resident (FE-23).</summary>
    public void Bill(Guid monthlyDueId, DateTime now)
    {
        if (!IsSharePending)
        {
            throw new InvalidOperationException($"The resident share cannot be billed while it is {ShareStatus}.");
        }
        ShareStatus = ResidentShareStatus.Billed;
        MonthlyDueId = monthlyDueId; BilledAt = now;
    }

    /// <summary>The due it was billed on was deleted: the share is pending again and goes on the next due.</summary>
    public void ReleaseBill()
    {
        if (ShareStatus != ResidentShareStatus.Billed)
        {
            throw new InvalidOperationException($"The resident share is not billed (it is {ShareStatus}).");
        }
        ShareStatus = ResidentShareStatus.Pending;
        MonthlyDueId = null; BilledAt = null;
    }

    /// <summary>The due it was billed on is paid in full: the share is collected with it.</summary>
    public void CollectWithDue(DateTime now)
    {
        if (ShareStatus != ResidentShareStatus.Billed)
        {
            throw new InvalidOperationException($"The resident share is not billed (it is {ShareStatus}).");
        }
        ShareStatus = ResidentShareStatus.Collected;
        SettledAt = now;
    }
}
