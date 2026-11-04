namespace SmartLiving.Api.Features.Billing;

/// <summary>
/// New electricity or water rate (VND per kWh / m³) of a Mini-House from the month <see cref="EffectiveFrom"/>
/// (<c>yyyy-MM</c>, this month when empty).
/// </summary>
public sealed record ConfigureUtilityRateRequest(Guid? MiniHouseId, string? UtilityType, decimal? UnitPrice, string? EffectiveFrom);
