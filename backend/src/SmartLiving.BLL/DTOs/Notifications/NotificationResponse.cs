namespace SmartLiving.BLL.DTOs.Notifications;

/// <summary>FE-19 in-app notification of the signed-in user.</summary>
public sealed record NotificationResponse(
    Guid Id,
    string Type,
    string Title,
    string Content,
    string? ReferenceType,
    Guid? ReferenceId,
    bool IsRead,
    DateTime CreatedAt);
