namespace SmartLiving.Domain.Entities;

public static class ReadingKind
{
    public const string Periodic = "Periodic";
    public const string Starting = "Starting";
    public const string Closing = "Closing";
}

/// <summary>Official electricity or water index for a room and period (FE-07, FE-08).</summary>
public sealed class MeterReading
{
    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public string UtilityType { get; private set; } = Entities.UtilityType.Electricity;
    public string PeriodMonth { get; private set; } = string.Empty;
    public string ReadingKind { get; private set; } = Entities.ReadingKind.Periodic;
    public decimal PreviousIndex { get; private set; }
    public decimal CurrentIndex { get; private set; }
    public string? PhotoUrl { get; private set; }
    public string? Note { get; private set; }
    public bool IsBilled { get; private set; }
    public Guid RecordedBy { get; private set; }
    public DateTime RecordedAt { get; private set; }

    /// <summary>BR-26: consumption = current − previous.</summary>
    public decimal Consumption => CurrentIndex - PreviousIndex;

    private MeterReading() { }

    public MeterReading(Guid id, Guid roomId, string utilityType, string periodMonth, string readingKind,
        decimal previousIndex, decimal currentIndex, Guid recordedBy, DateTime now)
    {
        if (currentIndex < previousIndex)
        {
            throw new ArgumentException("Current index must be greater than or equal to the previous index (BR-25).", nameof(currentIndex));
        }
        Id = id; RoomId = roomId; UtilityType = utilityType; PeriodMonth = periodMonth; ReadingKind = readingKind;
        PreviousIndex = previousIndex; CurrentIndex = currentIndex; RecordedBy = recordedBy; RecordedAt = now;
    }

    /// <summary>BR-27: a billed reading is locked.</summary>
    public void MarkBilled() => IsBilled = true;

    public void Correct(decimal previousIndex, decimal currentIndex, string? photoUrl, string? note)
    {
        if (IsBilled) throw new InvalidOperationException("Billed readings cannot be corrected.");
        if (previousIndex < 0 || currentIndex < previousIndex) throw new ArgumentException("Invalid meter indices.");
        PreviousIndex = previousIndex;
        CurrentIndex = currentIndex;
        PhotoUrl = photoUrl;
        Note = note;
    }
}
