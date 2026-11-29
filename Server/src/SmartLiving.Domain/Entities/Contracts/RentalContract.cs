namespace SmartLiving.Domain.Entities;

public static class ContractStatus
{
    public const string Draft = "Draft";
    public const string Active = "Active";
    public const string Renewed = "Renewed";
    public const string Terminated = "Terminated";
    public const string Expired = "Expired";
}

/// <summary>Rental contract for a room and its responsible resident (FE-22, BR-47).</summary>
public sealed class RentalContract
{
    public Guid Id { get; private set; }
    public string ContractNo { get; private set; } = string.Empty;
    public Guid MiniHouseId { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid ResidentId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal MonthlyRent { get; private set; }
    public decimal DepositAmount { get; private set; }
    public int PaymentDueDay { get; private set; }
    public string? Terms { get; private set; }
    public string? FileUrl { get; private set; }
    public Guid? RenewedFromId { get; private set; }
    public string? TerminationReason { get; private set; }
    public DateTime? TerminatedAt { get; private set; }
    public string Status { get; private set; } = ContractStatus.Draft;
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private RentalContract() { }

    public RentalContract(Guid id, string contractNo, Guid miniHouseId, Guid roomId, Guid residentId,
        DateOnly startDate, DateOnly endDate, decimal monthlyRent, decimal depositAmount, int paymentDueDay,
        Guid createdBy, DateTime now, string? terms = null, Guid? renewedFromId = null, string status = ContractStatus.Draft)
    {
        Id = id; ContractNo = contractNo; MiniHouseId = miniHouseId; RoomId = roomId; ResidentId = residentId;
        StartDate = startDate; EndDate = endDate; MonthlyRent = monthlyRent; DepositAmount = depositAmount;
        PaymentDueDay = paymentDueDay; CreatedBy = createdBy; CreatedAt = now; UpdatedAt = now;
        Terms = terms; RenewedFromId = renewedFromId; Status = status;
    }

    /// <summary>UC-104: the deposit has been received; the contract takes effect.</summary>
    public void Activate(decimal depositAmount, DateTime now)
    {
        DepositAmount = depositAmount;
        Status = ContractStatus.Active;
        UpdatedAt = now;
    }

    /// <summary>UC-105: replaced by a successor contract.</summary>
    public void MarkRenewed(DateTime now)
    {
        Status = ContractStatus.Renewed;
        UpdatedAt = now;
    }

    /// <summary>The end date passed without renewal or termination; the days it was in force can still be billed.</summary>
    public void Expire(DateTime now)
    {
        Status = ContractStatus.Expired;
        UpdatedAt = now;
    }

    /// <summary>UC-106: ended early with a reason; no new bills are issued under it.</summary>
    public void Terminate(string reason, DateTime now)
    {
        Status = ContractStatus.Terminated;
        TerminationReason = reason;
        TerminatedAt = now;
        UpdatedAt = now;
    }
}
