namespace SmartLiving.Api.Features.Rooms;

public sealed record CreateRoomRequest(Guid MiniHouseId, string RoomCode, int? Floor, decimal? Area,
    decimal MonthlyPrice, int Capacity, string? ElectricMeterCode = null, string? WaterMeterCode = null,
    string? Description = null);
