using System.Globalization;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Ai;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed record AnomalyRun(int Checked, int Created, bool AiUnavailable);

public sealed partial class DetectUtilityAnomalyHandler(
    IAiAnomalyAlertRepository alerts,
    IAiDiagnosisClient ai,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<DetectUtilityAnomalyHandler> logger)
{
    public const int HistoryPeriods = 6;
    public const int MinHistory = 2;

    public async Task<AnomalyRun> HandleAsync(DateTime since, CancellationToken cancellationToken)
    {
        var candidates = await alerts.ListCandidatesAsync(since, cancellationToken);
        var created = 0;
        foreach (var reading in candidates)
        {
            var history = await alerts.ListHistoryAsync(reading.RoomId, reading.UtilityType, reading.PeriodMonth, HistoryPeriods, cancellationToken);
            if (history.Count < MinHistory)
            {
                continue;
            }
            AiAnomalyResult result;
            try
            {
                result = await ai.DetectAnomalyAsync(reading.UtilityType, [.. history.Reverse(), reading.Consumption], cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException
                                           or InvalidOperationException or System.Text.Json.JsonException)
            {
                LogAiUnavailable(logger, ex);
                return new AnomalyRun(candidates.Count, created, true);
            }
            if (!result.IsAnomaly || SeverityOf(result.Severity) is not { } severity)
            {
                continue;
            }
            var alert = new AiAnomalyAlert(Guid.NewGuid(), reading.RoomId, reading.ReadingId, reading.UtilityType, result.Baseline,
                reading.Consumption, Math.Min(result.DeviationPercent, 99999m), severity, clock.GetUtcNow().UtcDateTime);
            await alerts.AddAsync(alert, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            created++;
            await NotifyAsync(reading, alert, cancellationToken);
        }
        return new AnomalyRun(candidates.Count, created, false);
    }

    private async Task NotifyAsync(AnomalyCandidate reading, AiAnomalyAlert alert, CancellationToken cancellationToken)
    {
        var electricity = reading.UtilityType == UtilityType.Electricity;
        var unit = electricity ? "kWh" : "m³";
        var what = electricity ? "Điện" : "Nước";
        var period = PeriodText(reading.PeriodMonth);
        var facts = $"{what} kỳ {period} là {alert.CurrentValue:0.##} {unit}, cao hơn mức thường ngày {alert.BaselineValue:0.##} {unit} khoảng {alert.DeviationPercent:0}%.";
        var advice = electricity
            ? "Kiểm tra thiết bị điện để quên bật, bình nóng lạnh hoặc máy lạnh chạy liên tục, và dấu hiệu rò điện."
            : "Kiểm tra vòi nước, bồn cầu và đường ống xem có rò rỉ không.";
        var title = $"Cảnh báo {what.ToLowerInvariant()} tăng bất thường – phòng {reading.RoomCode}";
        try
        {
            await notifications.NotifyAsync(reading.OwnerId, NotificationType.System, title, $"Phòng {reading.RoomCode} ({reading.MiniHouseName}): {facts}",
                nameof(AiAnomalyAlert), alert.Id, cancellationToken);
            foreach (var userId in await alerts.ListResidentUserIdsAsync(reading.RoomId, NextMonth(reading.PeriodMonth), cancellationToken))
            {
                await notifications.NotifyAsync(userId, NotificationType.System, title, $"{facts} {advice}", nameof(AiAnomalyAlert), alert.Id, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogNotifyFailed(logger, ex, alert.Id);
        }
    }

    private static string? SeverityOf(string? value) => value?.ToUpperInvariant() switch
    {
        "HIGH" => AlertSeverity.High,
        "MEDIUM" => AlertSeverity.Medium,
        "LOW" => AlertSeverity.Low,
        _ => null,
    };

    private static DateOnly NextMonth(string period) =>
        DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var first)
            ? first.AddMonths(1)
            : DateOnly.MaxValue;

    private static string PeriodText(string period) =>
        DateTime.TryParseExact(period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToString("MM/yyyy", CultureInfo.InvariantCulture)
            : period;

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI service unavailable; utility anomaly detection will retry on the next run.")]
    private static partial void LogAiUnavailable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Anomaly alert {AlertId} was stored but a notification could not be delivered.")]
    private static partial void LogNotifyFailed(ILogger logger, Exception exception, Guid alertId);
}
