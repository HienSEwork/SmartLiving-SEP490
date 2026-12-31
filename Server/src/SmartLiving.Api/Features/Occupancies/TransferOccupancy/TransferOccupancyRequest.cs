namespace SmartLiving.Api.Features.Occupancies;

/// <summary><c>NextRepresentativeOccupancyId</c>: who represents the old room when its representative moves out of it.</summary>
public sealed record TransferOccupancyRequest(
    Guid NewRoomId,
    DateOnly? TransferDate = null,
    bool IsRepresentative = false,
    string? Note = null,
    Guid? NextRepresentativeOccupancyId = null);
