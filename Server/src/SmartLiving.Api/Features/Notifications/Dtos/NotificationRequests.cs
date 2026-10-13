namespace SmartLiving.Api.Features.Notifications;

/// <summary>UC-90 channels chosen for one notification type.</summary>
public sealed record NotificationPreferenceItem(string? Type, bool InApp, bool Push, bool Email);

/// <summary>UC-90 Configure Notification Preferences: the types to change (others keep their current setting).</summary>
public sealed record UpdateNotificationPreferencesRequest(IReadOnlyList<NotificationPreferenceItem>? Preferences);

/// <summary>UC-91 Publish Building Announcement to the residents of a Mini-House.</summary>
public sealed record PublishAnnouncementRequest(Guid MiniHouseId, string? Title, string? Content);
