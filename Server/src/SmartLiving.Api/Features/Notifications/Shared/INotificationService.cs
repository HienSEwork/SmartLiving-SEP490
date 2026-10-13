namespace SmartLiving.Api.Features.Notifications;

/// <summary>
/// FE-19 public contract: how other features send notifications (owner: AnNCH). The recipient's preferences
/// decide the channels (BR-43).
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Sends a notification to a user according to their preferences: stored in-app unless disabled, pushed when
    /// enabled. A push failure is logged and never fails the caller's business action (CR12).
    /// </summary>
    Task NotifyAsync(Guid userId, string type, string title, string content, string? referenceType, Guid? referenceId, CancellationToken cancellationToken);

    /// <summary>Queues an in-app system notification without checking preferences. The caller commits it with its own unit of work.</summary>
    Task EnqueueSystemAsync(Guid userId, string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken);
}
