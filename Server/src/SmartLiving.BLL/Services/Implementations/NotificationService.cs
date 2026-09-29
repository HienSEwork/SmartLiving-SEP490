using AutoMapper;
using SmartLiving.BLL.DTOs.Notifications;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class NotificationService(INotificationRepository notificationRepository, IMapper mapper) : INotificationService
{
    public async Task<IReadOnlyList<NotificationResponse>> ListForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var notifications = await notificationRepository.FindAsync(n => n.UserId == userId, cancellationToken);
        return mapper.Map<List<NotificationResponse>>(notifications.OrderByDescending(n => n.CreatedAt));
    }
}
