namespace SmartLiving.Api.Features.MiniHouses;

public sealed record UpdateMiniHouseRequest(
    string Name,
    string Address,
    string? Ward = null,
    string? District = null,
    string? City = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    string? Description = null);
