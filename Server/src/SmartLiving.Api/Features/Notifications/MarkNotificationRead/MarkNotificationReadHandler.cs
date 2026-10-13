using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class MarkNotificationReadHandler(
    INotificationRepository notificationRepository, IUnitOfWork unitOfWork, TimeProvider clock, IMapper mapper)
{
    /// <summary>Idempotent.</summary>
    /// <exception cref="BusinessException">NOT_FOUND when the notification does not exist or is not the user's.</exception>
    public async Task<NotificationResponse> HandleAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken)
    {
        var notification = await notificationRepository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null || notification.UserId != userId)
        {
            throw BusinessException.NotFound("notification");     // BR-43: other users' notifications do not exist for you
        }
        if (!notification.IsRead)
        {
            notification.MarkRead(clock.GetUtcNow().UtcDateTime);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return mapper.Map<NotificationResponse>(notification);
    }
}
