namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-105: the new end date is required; omitted terms are copied from the current contract.</summary>
public sealed record RenewContractRequest(
    DateOnly NewEndDate,
    decimal? MonthlyRent = null,
    decimal? DepositAmount = null,
    int? PaymentDueDay = null,
    string? Terms = null);
