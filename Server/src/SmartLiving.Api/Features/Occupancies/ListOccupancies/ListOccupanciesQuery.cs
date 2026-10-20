namespace SmartLiving.Api.Features.Occupancies;

public sealed record ListOccupanciesQuery(
    Guid? MiniHouseId = null,
    Guid? RoomId = null,
    Guid? ResidentId = null,
    string? Status = null,
    string? Search = null);
