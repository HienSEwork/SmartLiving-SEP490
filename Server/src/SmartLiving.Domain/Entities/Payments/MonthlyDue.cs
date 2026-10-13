namespace SmartLiving.Domain.Entities;

public static class MonthlyDueStatus
{
    public const string Unpaid = "Unpaid";
    public const string PartiallyPaid = "PartiallyPaid";
    public const string Paid = "Paid";
    public const string Overdue = "Overdue";
    public const string Cancelled = "Cancelled";
}

/// <summary>Amount due for a contract and period: rent plus issued utilities (FE-23, BR-48).</summary>
public sealed class MonthlyDue
{
    public Guid Id { get; private set; }
    public Guid ContractId { get; private set; }
    public Guid? InvoiceId { get; private set; }
    public string PeriodMonth { get; private set; } = string.Empty;
    public decimal RentAmount { get; private set; }
    public decimal UtilityAmount { get; private set; }
    public decimal OtherAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public string Status { get; private set; } = MonthlyDueStatus.Unpaid;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private MonthlyDue() { }

    public MonthlyDue(Guid id, Guid contractId, Guid? invoiceId, string periodMonth, decimal rentAmount,
        decimal utilityAmount, decimal otherAmount, DateOnly dueDate, DateTime now)
    {
        Id = id; ContractId = contractId; InvoiceId = invoiceId; PeriodMonth = periodMonth; RentAmount = rentAmount;
        UtilityAmount = utilityAmount; OtherAmount = otherAmount; TotalAmount = rentAmount + utilityAmount + otherAmount;
        DueDate = dueDate; CreatedAt = now; UpdatedAt = now;
    }
}
