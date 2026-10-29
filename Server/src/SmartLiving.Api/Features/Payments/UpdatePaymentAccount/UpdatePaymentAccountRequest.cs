namespace SmartLiving.Api.Features.Payments;

/// <summary>Bank account residents of a Mini-House transfer to.</summary>
public sealed record UpdatePaymentAccountRequest(string? BankName, string? AccountNumber, string? AccountHolder, string? Note);
