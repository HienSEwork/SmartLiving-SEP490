namespace SmartLiving.Api.Features.Notifications;

/// <summary>UC-90 channels chosen for one notification type.</summary>
public sealed record NotificationPreferenceItem(string? Type, bool InApp, bool Push, bool Email);

/// <summary>UC-90 Configure Notification Preferences: the types to change (others keep their current setting).</summary>
public sealed record UpdateNotificationPreferencesRequest(IReadOnlyList<NotificationPreferenceItem>? Preferences);
