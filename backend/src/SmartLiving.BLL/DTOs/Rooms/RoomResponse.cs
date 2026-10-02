namespace SmartLiving.BLL.DTOs.Rooms;

/// <summary>FE-04 read model returned to clients.</summary>
public sealed record RoomResponse(Guid Id, Guid MiniHouseId, string RoomCode, int? Floor, decimal? Area, decimal MonthlyPrice, int Capacity, string Status);
