using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class ListNotificationsHandler(INotificationRepository notificationRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<NotificationResponse>> HandleAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken) =>
        mapper.Map<List<NotificationResponse>>(await notificationRepository.ListForUserAsync(userId, unreadOnly, cancellationToken));
}
