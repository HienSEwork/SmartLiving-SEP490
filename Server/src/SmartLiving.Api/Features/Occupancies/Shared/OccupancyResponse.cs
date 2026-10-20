namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 read model returned to clients with room, resident, and building context.</summary>
public sealed record OccupancyResponse(
    Guid Id,
    Guid RoomId,
    string? RoomCode,
    Guid MiniHouseId,
    string? MiniHouseName,
    Guid ResidentId,
    string? ResidentName,
    string? ResidentPhone,
    string? ResidentIdentityNo,
    DateOnly CheckInDate,
    DateOnly? CheckOutDate,
    bool IsRepresentative,
    string? TempResidenceNote,
    Guid? TransferredFromId,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);
