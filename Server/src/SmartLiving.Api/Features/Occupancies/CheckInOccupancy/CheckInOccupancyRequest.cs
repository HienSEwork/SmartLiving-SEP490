namespace SmartLiving.Api.Features.Occupancies;

public sealed record CheckInOccupancyRequest(
    DateOnly? CheckInDate = null,
    string? TempResidenceNote = null);
