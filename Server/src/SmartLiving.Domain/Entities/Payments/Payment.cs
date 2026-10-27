namespace SmartLiving.Domain.Entities;

public static class PaymentMethod
{
    public const string Cash = "Cash";
    public const string BankTransfer = "BankTransfer";
}

public static class PaymentStatus
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Rejected = "Rejected";
}

/// <summary>A payment recorded against a monthly due; the owner confirms it (FE-23, BR-48). Not a payment gateway.</summary>
public sealed class Payment
{
    public Guid Id { get; private set; }
    public Guid MonthlyDueId { get; private set; }
    public decimal Amount { get; private set; }
    public string Method { get; private set; } = PaymentMethod.Cash;
    public string? ReferenceCode { get; private set; }
    public string? EvidenceUrl { get; private set; }
    public DateTime PaidAt { get; private set; }
    public string Status { get; private set; } = PaymentStatus.Pending;
    public Guid RecordedBy { get; private set; }
    public Guid? ConfirmedBy { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public string? RejectReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private Payment() { }

    public Payment(Guid id, Guid monthlyDueId, decimal amount, string method, string? referenceCode, DateTime paidAt,
        Guid recordedBy, DateTime now)
    {
        Id = id; MonthlyDueId = monthlyDueId; Amount = amount; Method = method; ReferenceCode = referenceCode;
        PaidAt = paidAt; RecordedBy = recordedBy; CreatedAt = now;
    }

    /// <summary>Private storage path of the transfer receipt the resident attached.</summary>
    public void AttachEvidence(string storagePath) => EvidenceUrl = storagePath;

    /// <summary>UC-109: the managing owner confirms the money was received (BR-48).</summary>
    public void Confirm(Guid confirmedBy, DateTime now)
    {
        Status = PaymentStatus.Confirmed;
        ConfirmedBy = confirmedBy;
        ConfirmedAt = now;
        RejectReason = null;
    }

    /// <summary>UC-109: the managing owner rejects a payment that was not received.</summary>
    public void Reject(Guid rejectedBy, string reason, DateTime now)
    {
        Status = PaymentStatus.Rejected;
        ConfirmedBy = rejectedBy;
        ConfirmedAt = now;
        RejectReason = reason;
    }
}
