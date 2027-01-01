namespace SmartLiving.Domain.Entities;

public static class UtilityType
{
    public const string Electricity = "Electricity";
    public const string Water = "Water";
}

/// <summary>Electricity or water unit price for a Mini-House (FE-09). A new tariff never rewrites issued bills.</summary>
public sealed class UtilityTariff
{
    public Guid Id { get; private set; }
    public Guid MiniHouseId { get; private set; }
    public string UtilityType { get; private set; } = Entities.UtilityType.Electricity;
    public decimal UnitPrice { get; private set; }
    public string Unit { get; private set; } = "kWh";
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private UtilityTariff() { }

    public UtilityTariff(Guid id, Guid miniHouseId, string utilityType, decimal unitPrice, string unit,
        DateOnly effectiveFrom, Guid createdBy, DateTime now)
    {
        Id = id; MiniHouseId = miniHouseId; UtilityType = utilityType; UnitPrice = unitPrice; Unit = unit;
        EffectiveFrom = effectiveFrom; CreatedBy = createdBy; CreatedAt = now;
    }

    /// <summary>Corrects the price of this tariff; bills already issued keep the price they were issued with.</summary>
    public void ChangePrice(decimal unitPrice) => UnitPrice = unitPrice;

    /// <summary>A newer tariff takes over from the day after <paramref name="lastDay"/>.</summary>
    public void EndOn(DateOnly lastDay) => EffectiveTo = lastDay;

    public void Reopen() => EffectiveTo = null;
}
