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

/// <summary>UC-90 channels of one notification type. Types without a saved row use the defaults.</summary>
public sealed record NotificationPreferenceResponse(string Type, bool InApp, bool Push, bool Email);
