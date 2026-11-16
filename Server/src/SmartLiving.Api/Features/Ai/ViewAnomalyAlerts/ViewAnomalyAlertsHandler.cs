using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed record AnomalyAlertFilter(string? UtilityType, string? Severity, string? Status);

public sealed class ViewAnomalyAlertsHandler(IAiAnomalyAlertRepository alerts)
{
    private static readonly string[] Types = [UtilityType.Electricity, UtilityType.Water];
    private static readonly string[] Severities = [AlertSeverity.Low, AlertSeverity.Medium, AlertSeverity.High];
    private static readonly string[] Statuses = [AlertStatus.Open, AlertStatus.Acknowledged, AlertStatus.Dismissed];

    public async Task<IReadOnlyList<AiAnomalyAlertResponse>> HandleAsync(Actor actor, AnomalyAlertFilter filter, CancellationToken cancellationToken)
    {
        var type = OneOf(filter.UtilityType, Types, "utilityType");
        var severity = OneOf(filter.Severity, Severities, "severity");
        var status = OneOf(filter.Status, Statuses, "status");

        IEnumerable<AnomalyAlertRow> rows;
        if (actor.Role == AppRoles.Owner)
        {
            rows = await alerts.ListRowsAsync(actor.UserId, null, cancellationToken);
        }
        else
        {
            var rooms = await alerts.ListOccupiedRoomsAsync(actor.UserId, cancellationToken);
            if (rooms.Count == 0)
            {
                return [];
            }
            var since = rooms.ToDictionary(r => r.RoomId, r => r.FromPeriod);
            rows = (await alerts.ListRowsAsync(null, since.Keys, cancellationToken))
                .Where(r => string.CompareOrdinal(r.PeriodMonth, since[r.RoomId]) >= 0);
        }
        return rows
            .Where(r => (type is null || r.UtilityType == type) && (severity is null || r.Severity == severity) && (status is null ? r.Status != AlertStatus.Dismissed : r.Status == status))
            .Select(AiAnomalyAlertResponse.From)
            .ToList();
    }

    private static string? OneOf(string? value, string[] allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase))
               ?? throw new BusinessException(ErrorKind.Validation, "MSG03", $"Giá trị lọc không hợp lệ. Chọn một trong: {string.Join(", ", allowed)}.", field);
    }
}
