using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>Badge of the notification bell.</summary>
public sealed record UnreadCountResponse(int UnreadCount);

public sealed class GetUnreadCountHandler(INotificationRepository notificationRepository)
{
    public async Task<UnreadCountResponse> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        new(await notificationRepository.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken));
}
