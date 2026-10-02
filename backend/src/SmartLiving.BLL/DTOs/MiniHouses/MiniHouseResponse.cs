namespace SmartLiving.BLL.DTOs.MiniHouses;

/// <summary>FE-03 Mini-House card. Room counts are derived from Rooms, never stored.</summary>
public sealed record MiniHouseResponse(
    Guid Id,
    string Name,
    string Address,
    string? District,
    string? City,
    string VerificationStatus,
    int RoomCount,
    int OccupiedRooms);
