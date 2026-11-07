namespace SmartLiving.Api.Features.Billing;

/// <summary>Billing period (<c>yyyy-MM</c>) whose bills are generated, optionally for one Mini-House.</summary>
public sealed record GenerateUtilityBillsRequest(string? PeriodMonth, Guid? MiniHouseId);
