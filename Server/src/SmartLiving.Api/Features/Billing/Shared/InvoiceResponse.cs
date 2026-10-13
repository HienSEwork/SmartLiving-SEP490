namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 read model returned to clients.</summary>
public sealed record InvoiceResponse(Guid Id, string InvoiceNo, Guid RoomId, string PeriodMonth, decimal TotalAmount, DateOnly DueDate, string Status, DateTime? IssuedAt);
