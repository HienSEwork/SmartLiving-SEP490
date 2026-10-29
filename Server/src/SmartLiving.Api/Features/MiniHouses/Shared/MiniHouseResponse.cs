namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Mini-House card and details. Room counts are derived from Rooms, never stored.</summary>
public sealed record MiniHouseResponse(
    Guid Id,
    Guid OwnerId,
    string Name,
    string Address,
    string? Ward,
    string? District,
    string? City,
    decimal? Latitude,
    decimal? Longitude,
    string? Description,
    string VerificationStatus,
    string? RejectReason,
    string Status,
    int RoomCount,
    int OccupiedRooms,
    DateTime CreatedAt,
    DateTime UpdatedAt);
