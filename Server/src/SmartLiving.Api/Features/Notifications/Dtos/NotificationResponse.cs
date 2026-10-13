namespace SmartLiving.Api.Features.Notifications;

/// <summary>FE-19 in-app notification of the signed-in user.</summary>
public sealed record NotificationResponse(
    Guid Id,
    string Type,
    string Title,
    string Content,
    string? ReferenceType,
    Guid? ReferenceId,
    bool IsRead,
    DateTime? ReadAt,
    DateTime CreatedAt);

/// <summary>Badge of the notification bell.</summary>
public sealed record UnreadCountResponse(int UnreadCount);

/// <summary>Result of UC-89 "mark all as read".</summary>
public sealed record MarkAllReadResponse(int MarkedCount);

/// <summary>UC-90 channels of one notification type. Types without a saved row use the defaults.</summary>
public sealed record NotificationPreferenceResponse(string Type, bool InApp, bool Push, bool Email);

/// <summary>UC-91 result: the announcement is stored as one notification per current resident.</summary>
public sealed record AnnouncementResponse(Guid MiniHouseId, string Title, int RecipientCount, DateTime PublishedAt);
