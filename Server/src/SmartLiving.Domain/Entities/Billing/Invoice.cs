namespace SmartLiving.Domain.Entities;

public static class InvoiceStatus
{
    public const string Draft = "Draft";
    public const string Issued = "Issued";
    public const string Paid = "Paid";
    public const string Void = "Void";
}

/// <summary>Utility bill for a room and period (FE-09). One non-void bill per room per period (BR-30).</summary>
public sealed class Invoice
{
    public Guid Id { get; private set; }
    public string InvoiceNo { get; private set; } = string.Empty;
    public Guid RoomId { get; private set; }
    public Guid? OccupancyId { get; private set; }
    public string PeriodMonth { get; private set; } = string.Empty;
    public decimal SubtotalAmount { get; private set; }
    public decimal AdjustmentAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public string Status { get; private set; } = InvoiceStatus.Draft;
    public string? VoidReason { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime? IssuedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private Invoice() { }

    public Invoice(Guid id, string invoiceNo, Guid roomId, Guid? occupancyId, string periodMonth, DateOnly dueDate,
        Guid createdBy, DateTime now)
    {
        Id = id; InvoiceNo = invoiceNo; RoomId = roomId; OccupancyId = occupancyId; PeriodMonth = periodMonth;
        DueDate = dueDate; CreatedBy = createdBy; CreatedAt = now; UpdatedAt = now;
    }

    /// <summary>Issues the bill with the sum of its lines; an issued bill is what the monthly due charges (FE-23).</summary>
    public void Issue(decimal subtotal, DateTime now)
    {
        if (Status != InvoiceStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft bill can be issued.");
        }
        SubtotalAmount = subtotal;
        TotalAmount = subtotal + AdjustmentAmount;
        Status = InvoiceStatus.Issued;
        IssuedAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// Cancels a wrong bill that no monthly due charges: it stays in the history as Void with the reason, and the room
    /// can be billed again for the period (BR-30 only counts non-void bills).
    /// </summary>
    public void MarkVoid(string reason, DateTime now)
    {
        if (Status != InvoiceStatus.Issued)
        {
            throw new InvalidOperationException("Only an issued, unpaid bill can be cancelled.");
        }
        Status = InvoiceStatus.Void;
        VoidReason = reason;
        UpdatedAt = now;
    }

    /// <summary>The monthly due that charges this bill has been paid in full.</summary>
    public void MarkPaid(DateTime now)
    {
        if (Status == InvoiceStatus.Issued)
        {
            Status = InvoiceStatus.Paid;
            UpdatedAt = now;
        }
    }
}
