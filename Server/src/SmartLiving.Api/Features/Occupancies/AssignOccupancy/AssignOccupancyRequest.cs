namespace SmartLiving.Api.Features.Occupancies;

public sealed record AssignOccupancyRequest(
    Guid RoomId,
    Guid ResidentId,
    DateOnly CheckInDate,
    bool IsRepresentative,
    string? TempResidenceNote = null);
