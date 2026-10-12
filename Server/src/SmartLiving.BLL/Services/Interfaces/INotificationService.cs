using SmartLiving.BLL.DTOs.Notifications;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-19 Notification business logic (owner: PhucNV).</summary>
public interface INotificationService
{
    /// <summary>Notifications addressed to <paramref name="userId"/>, newest first.</summary>
    Task<IReadOnlyList<NotificationResponse>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Queues an in-app system notification. The caller commits it with its own unit of work.</summary>
    Task EnqueueSystemAsync(Guid userId, string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken);
}
