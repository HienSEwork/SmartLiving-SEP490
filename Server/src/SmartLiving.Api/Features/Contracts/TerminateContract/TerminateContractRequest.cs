namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// UC-106 input. The optional settlement records what happened to the deposit: the part returned to the resident and
/// the part kept (unpaid rent or bills, damage), which together cannot exceed the deposit. It is written to the
/// contract history and sent to the resident.
/// </summary>
public sealed record TerminateContractRequest(
    string? Reason,
    decimal? DepositRefunded = null,
    decimal? DepositDeducted = null,
    string? SettlementNote = null);
