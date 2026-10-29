namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-104 deposit receipt. <see cref="PaymentMethod"/> is <c>Cash</c> or <c>BankTransfer</c>.</summary>
public sealed record ActivateContractRequest(
    decimal DepositAmount,
    DateOnly DepositReceivedOn,
    string? PaymentMethod,
    string? Note = null);
