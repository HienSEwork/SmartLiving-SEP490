namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 read model returned to clients.</summary>
public sealed record PaymentResponse(Guid Id, Guid MonthlyDueId, decimal Amount, string Method, string? ReferenceCode, DateTime PaidAt, string Status, DateTime? ConfirmedAt);
