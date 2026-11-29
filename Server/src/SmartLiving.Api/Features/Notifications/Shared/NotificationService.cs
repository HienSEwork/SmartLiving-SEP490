using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class NotificationService(
    INotificationRepository notificationRepository,
    INotificationPreferenceRepository preferenceRepository,
    NotificationPushService push,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : INotificationService
{
    public async Task NotifyAsync(Guid userId, string type, string title, string content, string? referenceType, Guid? referenceId,
        CancellationToken cancellationToken)
    {
        // Programming errors of the calling feature, not user input.
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A recipient is required.", nameof(userId));
        }
        if (!NotificationRules.Types.Contains(type))
        {
            throw new ArgumentException($"Unknown notification type '{type}'.", nameof(type));
        }
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("A notification needs a title and a content.", string.IsNullOrWhiteSpace(title) ? nameof(title) : nameof(content));
        }

        var preferences = await preferenceRepository.FindAsync(p => p.UserId == userId && p.Type == type, cancellationToken);
        if (NotificationRules.IsAlwaysInApp(type) || preferences.Count == 0 || preferences[0].InApp)
        {
            await notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), userId, type,
                NotificationRules.Truncate(title, NotificationRules.MaxTitleLength),
                NotificationRules.Truncate(content, NotificationRules.MaxContentLength), referenceType, referenceId,
                clock.GetUtcNow().UtcDateTime), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        await push.PushAsync([userId], type, title, content, cancellationToken);
    }

    public Task EnqueueSystemAsync(Guid userId, string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken) =>
        notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), userId, NotificationType.System,
            title, content, referenceType, referenceId, clock.GetUtcNow().UtcDateTime), cancellationToken);
}
