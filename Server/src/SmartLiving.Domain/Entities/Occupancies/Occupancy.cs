namespace SmartLiving.Domain.Entities;

public static class OccupancyStatus
{
    public const string Assigned = "Assigned";
    public const string Active = "Active";
    public const string CheckedOut = "CheckedOut";
    public const string Transferred = "Transferred";
}

/// <summary>Assignment of a resident to a room (FE-06). At most one active representative per room (BR-23).</summary>
public sealed class Occupancy
{
    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid ResidentId { get; private set; }
    public DateOnly CheckInDate { get; private set; }
    public DateOnly? CheckOutDate { get; private set; }
    public bool IsRepresentative { get; private set; }
    public string? TempResidenceNote { get; private set; }
    public Guid? TransferredFromId { get; private set; }
    public string Status { get; private set; } = OccupancyStatus.Assigned;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private Occupancy() { }

    public Occupancy(Guid id, Guid roomId, Guid residentId, DateOnly checkInDate, bool isRepresentative, DateTime now)
    {
        Id = id; RoomId = roomId; ResidentId = residentId; CheckInDate = checkInDate;
        IsRepresentative = isRepresentative; CreatedAt = now; UpdatedAt = now;
    }
}
