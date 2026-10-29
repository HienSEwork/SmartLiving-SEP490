namespace SmartLiving.Api.Features.Payments;

/// <summary>Billing period (<c>yyyy-MM</c>) to bill, optionally limited to one Mini-House.</summary>
public sealed record GenerateDuesRequest(string? Period, Guid? MiniHouseId);
