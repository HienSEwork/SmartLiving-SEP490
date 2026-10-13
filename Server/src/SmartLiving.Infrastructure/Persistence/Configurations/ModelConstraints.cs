using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Persistence.Configurations;

/// <summary>Helpers shared by the entity configurations to build CHECK constraints.</summary>
internal static class ModelConstraints
{
    public static readonly string[] NotificationTypes =
    [
        NotificationType.Maintenance, NotificationType.Bill, NotificationType.Payment,
        NotificationType.Contract, NotificationType.Announcement, NotificationType.System,
    ];

    /// <summary><c>Column IN ('A', 'B')</c>.</summary>
    public static string In(string column, params string[] values) =>
        $"{column} IN ({string.Join(", ", values.Select(v => $"'{v}'"))})";
}
