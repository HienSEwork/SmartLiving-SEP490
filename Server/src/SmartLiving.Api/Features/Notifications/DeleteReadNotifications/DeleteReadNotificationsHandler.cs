using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed record DeleteNotificationsResponse(int DeletedCount);

public sealed class DeleteReadNotificationsHandler(INotificationRepository notificationRepository, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public const int MaxDays = 3650;

    public async Task<DeleteNotificationsResponse> HandleAsync(Guid userId, int? olderThanDays, CancellationToken cancellationToken)
    {
        var days = olderThanDays ?? 0;
        if (days < 0 || days > MaxDays)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"Số ngày phải từ 0 đến {MaxDays}.", "olderThanDays");
        }
        DateTime? before = days == 0 ? null : clock.GetUtcNow().UtcDateTime.AddDays(-days);
        var old = await notificationRepository.ListReadTrackedAsync(userId, before, cancellationToken);
        if (old.Count > 0)
        {
            foreach (var notification in old)
            {
                notificationRepository.Remove(notification);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return new DeleteNotificationsResponse(old.Count);
    }
}
