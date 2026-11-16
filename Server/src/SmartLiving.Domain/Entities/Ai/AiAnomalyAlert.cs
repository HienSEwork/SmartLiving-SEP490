namespace SmartLiving.Domain.Entities;

public static class AlertSeverity
{
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
}

public static class AlertStatus
{
    public const string Open = "Open";
    public const string Acknowledged = "Acknowledged";
    public const string Dismissed = "Dismissed";
}

/// <summary>Abnormal electricity or water consumption detected for a meter reading (FE-21).</summary>
public sealed class AiAnomalyAlert
{
    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid MeterReadingId { get; private set; }
    public string UtilityType { get; private set; } = Entities.UtilityType.Electricity;
    public decimal BaselineValue { get; private set; }
    public decimal CurrentValue { get; private set; }
    public decimal DeviationPercent { get; private set; }
    public string Severity { get; private set; } = AlertSeverity.Low;
    public string Status { get; private set; } = AlertStatus.Open;
    public Guid? AcknowledgedBy { get; private set; }
    public DateTime? AcknowledgedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AiAnomalyAlert() { }

    public AiAnomalyAlert(Guid id, Guid roomId, Guid meterReadingId, string utilityType, decimal baselineValue,
        decimal currentValue, decimal deviationPercent, string severity, DateTime now)
    {
        Id = id; RoomId = roomId; MeterReadingId = meterReadingId; UtilityType = utilityType; BaselineValue = baselineValue;
        CurrentValue = currentValue; DeviationPercent = deviationPercent; Severity = severity; CreatedAt = now;
    }

    public void Dismiss(Guid by, DateTime now)
    {
        Status = AlertStatus.Dismissed;
        AcknowledgedBy = by;
        AcknowledgedAt = now;
    }
}
