namespace SmartLiving.Api.Features.Billing;

/// <summary>The room and billing period (<c>yyyy-MM</c>) to bill.</summary>
public sealed record GenerateUtilityBillRequest(Guid? RoomId, string? PeriodMonth);
