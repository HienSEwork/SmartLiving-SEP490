namespace SmartLiving.Api.Features.Occupancies;

public sealed record CheckOutOccupancyRequest(
    DateOnly? CheckOutDate = null,
    string? Note = null);
