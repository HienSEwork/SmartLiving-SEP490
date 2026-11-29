using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>Notification types, default channels and text rules shared by the FE-19 use cases.</summary>
internal static class NotificationRules
{
    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 200;
    public const int MinContentLength = 10;
    public const int MaxContentLength = 2000;

    /// <summary>Every notification type, in the order shown on the preferences screen.</summary>
    public static readonly string[] Types =
    [
        NotificationType.Maintenance, NotificationType.Bill, NotificationType.Payment,
        NotificationType.Contract, NotificationType.Announcement, NotificationType.System,
    ];

    /// <summary>BR-43: account/security (System) and payment notices cannot be switched off in-app.</summary>
    public static bool IsAlwaysInApp(string type) => type is NotificationType.System or NotificationType.Payment;

    /// <summary>Channels of a type the user never configured.</summary>
    public static NotificationPreferenceResponse Default(string type) => new(type, InApp: true, Push: true, Email: false);

    /// <summary>Trimmed text of <paramref name="minLength"/>-<paramref name="maxLength"/> characters without control characters
    /// (line breaks and tabs are allowed only when <paramref name="multiline"/>).</summary>
    public static string Required(string? value, string field, int minLength, int maxLength, bool multiline)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", $"Vui lòng nhập {field}.", field);
        }
        var trimmed = value.Trim();
        if (trimmed.Length < minLength || trimmed.Length > maxLength)
        {
            throw Invalid(field, $"{field} phải dài {minLength}-{maxLength} ký tự.");
        }
        if (trimmed.Any(c => char.IsControl(c) && !(multiline && c is '\n' or '\r' or '\t')))
        {
            throw Invalid(field, multiline
                ? $"{field} chứa ký tự không được phép."
                : $"{field} chỉ được nằm trên một dòng.");
        }
        return trimmed;
    }

    public static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];

    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "MSG03", message, field);
}
