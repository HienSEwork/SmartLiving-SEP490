namespace SmartLiving.Domain.Entities;

public static class CostParty
{
    public const string Owner = "Owner";
    public const string Resident = "Resident";
    public const string Shared = "Shared";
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

    private MaintenanceAssessment() { }

    public MaintenanceAssessment(Guid id, Guid requestId, string costParty, decimal materialCost, decimal laborCost,
        decimal residentShare, string? note, Guid assessedBy, DateTime now)
    {
        Id = id; RequestId = requestId; CostParty = costParty; MaterialCost = materialCost; LaborCost = laborCost;
        TotalCost = materialCost + laborCost; ResidentShare = residentShare;
        Note = note; AssessedBy = assessedBy; AssessedAt = now;
    }
}
