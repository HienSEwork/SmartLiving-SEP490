using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class DeleteNotificationHandler(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken)
    {
        var notification = await notificationRepository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null || notification.UserId != userId)
        {
            throw BusinessException.NotFound("notification");
        }
        notificationRepository.Remove(notification);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
