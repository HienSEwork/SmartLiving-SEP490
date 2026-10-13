using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>Result of UC-89 "mark all as read".</summary>
public sealed record MarkAllReadResponse(int MarkedCount);

public sealed class MarkAllNotificationsReadHandler(INotificationRepository notificationRepository, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<MarkAllReadResponse> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var unread = await notificationRepository.ListUnreadTrackedAsync(userId, cancellationToken);
        if (unread.Count > 0)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            foreach (var notification in unread)
            {
                notification.MarkRead(now);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return new MarkAllReadResponse(unread.Count);
    }
}
