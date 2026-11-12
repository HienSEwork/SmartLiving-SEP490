using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed record AiAnomalyAlertResponse(
    Guid Id,
    Guid RoomId,
    string RoomCode,
    string MiniHouseName,
    string UtilityType,
    string PeriodMonth,
    decimal BaselineValue,
    decimal CurrentValue,
    decimal DeviationPercent,
    string Severity,
    string Status,
    DateTime CreatedAt)
{
    public static AiAnomalyAlertResponse From(AnomalyAlertRow r) =>
        new(r.Id, r.RoomId, r.RoomCode, r.MiniHouseName, r.UtilityType, r.PeriodMonth, r.BaselineValue, r.CurrentValue,
            r.DeviationPercent, r.Severity, r.Status, r.CreatedAt);
}
