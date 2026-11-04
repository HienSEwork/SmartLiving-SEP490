namespace SmartLiving.Domain.Entities;

public static class InvoiceItemType
{
    public const string Electricity = "Electricity";
    public const string Water = "Water";
    public const string Service = "Service";
    public const string Adjustment = "Adjustment";
}

/// <summary>Line of a utility bill, linked to the meter reading it charges (FE-09).</summary>
public sealed class InvoiceItem
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid? MeterReadingId { get; private set; }
    public string ItemType { get; private set; } = InvoiceItemType.Electricity;
    public string Description { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Amount { get; private set; }

    private InvoiceItem() { }

    public InvoiceItem(Guid id, Guid invoiceId, Guid? meterReadingId, string itemType, string description,
        decimal quantity, decimal unitPrice)
    {
        Id = id; InvoiceId = invoiceId; MeterReadingId = meterReadingId; ItemType = itemType; Description = description;
        Quantity = quantity; UnitPrice = unitPrice; Amount = decimal.Round(quantity * unitPrice, 2);
    }

    /// <summary>The bill was cancelled: the line keeps its text and amount but no longer holds the reading (BR-27).</summary>
    public void ReleaseReading() => MeterReadingId = null;
}
