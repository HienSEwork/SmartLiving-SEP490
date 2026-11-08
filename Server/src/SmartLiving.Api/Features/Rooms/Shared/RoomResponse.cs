using System.Text.Json.Serialization;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>FE-04 read model returned to clients.</summary>
public sealed record RoomResponse(Guid Id, Guid MiniHouseId, string RoomCode, int? Floor, decimal? Area,
    decimal MonthlyPrice, int Capacity, string Status, string? ElectricMeterCode, string? WaterMeterCode,
    string? Description, DateTime CreatedAt, DateTime UpdatedAt)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<RoomOccupantResponse>? Occupants { get; init; }
}

public sealed record RoomOccupantResponse(Guid Id, string FullName, DateOnly CheckInDate, bool IsRepresentative);
