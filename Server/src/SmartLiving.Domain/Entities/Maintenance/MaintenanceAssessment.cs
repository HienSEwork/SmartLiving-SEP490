namespace SmartLiving.Domain.Entities;

public static class CostParty
{
    public const string Owner = "Owner";
    public const string Resident = "Resident";
    public const string Shared = "Shared";
}

/// <summary>
/// Collection of the resident's part of the cost: None when the resident pays nothing, otherwise Pending until the owner
/// records that it was collected or waives it. The owner collects it directly; it is not posted to the monthly dues (FE-23).
/// </summary>
public static class ResidentShareStatus
{
    public const string None = "None";
    public const string Pending = "Pending";
    public const string Collected = "Collected";
    public const string Waived = "Waived";

    public static readonly IReadOnlyList<string> All = [None, Pending, Collected, Waived];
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

    private MaintenanceAssessment() { }

    public MaintenanceAssessment(Guid id, Guid requestId, string costParty, decimal materialCost, decimal laborCost,
        decimal residentShare, string? note, Guid assessedBy, DateTime now)
    {
        Id = id; RequestId = requestId; CostParty = costParty; MaterialCost = materialCost; LaborCost = laborCost;
        TotalCost = materialCost + laborCost; ResidentShare = residentShare;
        Note = note; AssessedBy = assessedBy; AssessedAt = now;
        ShareStatus = residentShare > 0 ? ResidentShareStatus.Pending : ResidentShareStatus.None;
    }

    public bool IsSharePending => ShareStatus == ResidentShareStatus.Pending;

    /// <summary>Closes the resident's part: collected by the owner, or waived (the owner bears it after all).</summary>
    public void SettleShare(bool collected, string? note, Guid settledBy, DateTime now)
    {
        if (!IsSharePending)
        {
            throw new InvalidOperationException($"The resident share cannot be settled while it is {ShareStatus}.");
        }
        ShareStatus = collected ? ResidentShareStatus.Collected : ResidentShareStatus.Waived;
        SettlementNote = note; SettledBy = settledBy; SettledAt = now;
    }
}
