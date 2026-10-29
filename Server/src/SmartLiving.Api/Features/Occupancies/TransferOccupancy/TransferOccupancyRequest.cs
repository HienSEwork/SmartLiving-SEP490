namespace SmartLiving.Api.Features.Occupancies;

public sealed record TransferOccupancyRequest(
    Guid NewRoomId,
    DateOnly? TransferDate = null,
    bool IsRepresentative = false,
    string? Note = null);
