using AutoMapper;
using SmartLiving.BLL.DTOs.Notifications;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class NotificationService(INotificationRepository notificationRepository, IMapper mapper, TimeProvider clock) : INotificationService
{
    public async Task<IReadOnlyList<NotificationResponse>> ListForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var notifications = await notificationRepository.FindAsync(n => n.UserId == userId, cancellationToken);
        return mapper.Map<List<NotificationResponse>>(notifications.OrderByDescending(n => n.CreatedAt));
    }

    public Task EnqueueSystemAsync(Guid userId, string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken) =>
        notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), userId, NotificationType.System,
            title, content, referenceType, referenceId, clock.GetUtcNow().UtcDateTime), cancellationToken);
}
