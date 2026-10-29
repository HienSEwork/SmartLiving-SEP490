namespace SmartLiving.Domain.Entities;

/// <summary>
/// Bank account the residents of one Mini-House transfer their monthly payments to (FE-23). It is only shown as text
/// to the residents: payments are still recorded and confirmed by the owner, there is no payment gateway.
/// </summary>
public sealed class PaymentAccount
{
    public Guid MiniHouseId { get; private set; }
    public string BankName { get; private set; } = string.Empty;
    public string AccountNumber { get; private set; } = string.Empty;
    /// <summary>Account holder as printed by the bank (upper case, no accents).</summary>
    public string AccountHolder { get; private set; } = string.Empty;
    /// <summary>Optional instruction for the residents, e.g. the branch or a second contact.</summary>
    public string? Note { get; private set; }
    public Guid UpdatedBy { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PaymentAccount() { }

    public PaymentAccount(Guid miniHouseId, string bankName, string accountNumber, string accountHolder, string? note,
        Guid updatedBy, DateTime now)
    {
        MiniHouseId = miniHouseId;
        Update(bankName, accountNumber, accountHolder, note, updatedBy, now);
    }

    public void Update(string bankName, string accountNumber, string accountHolder, string? note, Guid updatedBy, DateTime now)
    {
        BankName = bankName; AccountNumber = accountNumber; AccountHolder = accountHolder; Note = note;
        UpdatedBy = updatedBy; UpdatedAt = now;
    }
}
