namespace SmartLiving.Api.Features.Payments;

/// <summary>
/// UC-108 Record Resident Payment. <see cref="Method"/>: Cash or BankTransfer; <see cref="ReferenceCode"/> is required
/// for a bank transfer; <see cref="PaidAt"/> defaults to now.
/// </summary>
public sealed record RecordPaymentRequest(decimal? Amount, string? Method, string? ReferenceCode, DateTime? PaidAt);
