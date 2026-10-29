namespace SmartLiving.Domain.Entities;

public static class RoomStatus
{
    public const string Vacant = "Vacant";
    public const string Occupied = "Occupied";
    public const string Maintenance = "Maintenance";
    public const string Inactive = "Inactive";
}

/// <summary>A rentable unit of a Mini-House (FE-04). Room code is unique within its Mini-House (BR-13).</summary>
public sealed class Room
{
    public Guid Id { get; private set; }
    public Guid MiniHouseId { get; private set; }
    public string RoomCode { get; private set; } = string.Empty;
    public int? Floor { get; private set; }
    public decimal? Area { get; private set; }
    public decimal MonthlyPrice { get; private set; }
    public int Capacity { get; private set; }
    public string? ElectricMeterCode { get; private set; }
    public string? WaterMeterCode { get; private set; }
    public string? Description { get; private set; }
    public string Status { get; private set; } = RoomStatus.Vacant;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Room() { }

    public Room(Guid id, Guid miniHouseId, string roomCode, int? floor, decimal? area, decimal monthlyPrice, int capacity,
        DateTime now)
    {
        Id = id; MiniHouseId = miniHouseId; RoomCode = roomCode; Floor = floor; Area = area;
        MonthlyPrice = monthlyPrice; Capacity = capacity; CreatedAt = now; UpdatedAt = now;
    }

    public void UpdateDetails(string roomCode, int? floor, decimal? area, decimal monthlyPrice, int capacity,
        string? electricMeterCode, string? waterMeterCode, string? description, string status, DateTime now)
    {
        RoomCode = roomCode; Floor = floor; Area = area; MonthlyPrice = monthlyPrice; Capacity = capacity;
        ElectricMeterCode = electricMeterCode; WaterMeterCode = waterMeterCode; Description = description;
        Status = status; UpdatedAt = now;
    }

    public void Deactivate(DateTime now)
    {
        Status = RoomStatus.Inactive;
        UpdatedAt = now;
    }

    public void SetStatus(string status, DateTime now)
    {
        Status = status;
        UpdatedAt = now;
    }
}
