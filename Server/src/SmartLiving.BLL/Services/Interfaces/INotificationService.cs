using SmartLiving.BLL.DTOs.Notifications;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>
/// FE-19 Notification business logic (UC-88 … UC-91, owner: AnNCH). A user only ever reads or changes their own
/// notifications and preferences (BR-43). Other features send notifications through <see cref="NotifyAsync"/>.
/// </summary>
public interface INotificationService
{
    /// <summary>UC-88 View Notifications: newest first, optionally only the unread ones.</summary>
    Task<IReadOnlyList<NotificationResponse>> ListForUserAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken);

    /// <summary>Number of unread notifications (bell badge).</summary>
    Task<UnreadCountResponse> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>UC-89 Mark Notification as Read (idempotent).</summary>
    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the notification does not exist or is not the user's.</exception>
    Task<NotificationResponse> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken);

    /// <summary>UC-89 Mark every unread notification of the user as read.</summary>
    Task<MarkAllReadResponse> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>UC-90 channels of every notification type (saved values or defaults).</summary>
    Task<IReadOnlyList<NotificationPreferenceResponse>> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>UC-90 Configure Notification Preferences.</summary>
    /// <exception cref="Exceptions.BusinessException">MSG02 / MSG03 when the list is empty, a type is unknown or repeated.</exception>
    Task<IReadOnlyList<NotificationPreferenceResponse>> UpdatePreferencesAsync(Guid userId, UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken);

    /// <summary>UC-91 Publish Building Announcement to the current residents of an owner's Mini-House (BR-10).</summary>
    /// <exception cref="Exceptions.BusinessException">
    /// MSG02 / MSG03 for invalid input, NOT_FOUND when the Mini-House does not exist or is inactive,
    /// MSG10 when it belongs to another owner.
    /// </exception>
    Task<AnnouncementResponse> PublishAnnouncementAsync(Guid ownerId, PublishAnnouncementRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Sends a notification to a user according to their preferences: stored in-app unless disabled, pushed when
    /// enabled. A push failure is logged and never fails the caller's business action (CR12).
    /// </summary>
    Task NotifyAsync(Guid userId, string type, string title, string content, string? referenceType, Guid? referenceId, CancellationToken cancellationToken);

    /// <summary>Queues an in-app system notification without checking preferences. The caller commits it with its own unit of work.</summary>
    Task EnqueueSystemAsync(Guid userId, string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken);
}
