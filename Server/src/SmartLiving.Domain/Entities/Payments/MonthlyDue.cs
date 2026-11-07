namespace SmartLiving.Domain.Entities;

public static class MonthlyDueStatus
{
    public const string Unpaid = "Unpaid";
    public const string PartiallyPaid = "PartiallyPaid";
    public const string Paid = "Paid";
    public const string Overdue = "Overdue";
    public const string Cancelled = "Cancelled";
}

/// <summary>
/// Amount due for a contract and period (FE-23, BR-48): rent plus issued utilities plus other charges.
/// <see cref="TotalAmount"/> always equals the sum of the three parts. An overdue due keeps its amount (no late fee).
/// </summary>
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
    /// <summary>When the "due soon" reminder was sent (sent once).</summary>
    public DateTime? ReminderSentAt { get; private set; }
    /// <summary>When the owner last sent a payment reminder by hand (at most one per day).</summary>
    public DateTime? LastRemindedAt { get; private set; }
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

    /// <summary>
    /// True while the utility bill can still be added: no bill attached yet and the due is unpaid or partly paid
    /// (not overdue, paid or cancelled: the resident was already told that amount).
    /// </summary>
    public bool CanAddUtilities => InvoiceId is null && Status is MonthlyDueStatus.Unpaid or MonthlyDueStatus.PartiallyPaid;

    /// <summary>
    /// Adds the utility bill of the period to a due created before the meters were read, so the resident pays rent
    /// and utilities together.
    /// </summary>
    public void AddUtilities(Guid invoiceId, decimal amount, DateOnly today, DateTime now)
    {
        if (!CanAddUtilities)
        {
            throw new InvalidOperationException("Utilities can only be added once, to an unpaid or partly paid due.");
        }
        InvoiceId = invoiceId;
        UtilityAmount += amount;
        TotalAmount = RentAmount + UtilityAmount + OtherAmount;
        UpdatedAt = now;
        RefreshStatus(today, now);
    }

    /// <summary>Amount still to be paid (never negative).</summary>
    public decimal Outstanding() => Math.Max(0, TotalAmount - PaidAmount);

    /// <summary>Records that the "due soon" reminder was sent.</summary>
    public void MarkReminderSent(DateTime now) => ReminderSentAt = now;

    /// <summary>Records a reminder the owner sent by hand.</summary>
    public void MarkReminded(DateTime now) => LastRemindedAt = now;

    /// <summary>UC-108 / UC-109: adds a confirmed payment and recalculates the status.</summary>
    public void ApplyPayment(decimal amount, DateOnly today, DateTime now)
    {
        PaidAmount += amount;
        RefreshStatus(today, now);
    }

    /// <summary>
    /// BR-48 status rule: Paid when fully paid; Overdue when the due date has passed and money is still owed;
    /// otherwise PartiallyPaid or Unpaid. Returns true when the due has just become Overdue.
    /// </summary>
    public bool RefreshStatus(DateOnly today, DateTime now)
    {
        if (Status == MonthlyDueStatus.Cancelled)
        {
            return false;
        }
        var previous = Status;
        Status = PaidAmount >= TotalAmount ? MonthlyDueStatus.Paid
            : today > DueDate ? MonthlyDueStatus.Overdue
            : PaidAmount > 0 ? MonthlyDueStatus.PartiallyPaid
            : MonthlyDueStatus.Unpaid;
        if (Status != previous)
        {
            UpdatedAt = now;
        }
        return Status == MonthlyDueStatus.Overdue && previous != MonthlyDueStatus.Overdue;
    }
}
