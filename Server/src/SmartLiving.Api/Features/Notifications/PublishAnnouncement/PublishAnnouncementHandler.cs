using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class PublishAnnouncementHandler(
    INotificationRepository notificationRepository,
    INotificationPreferenceRepository preferenceRepository,
    NotificationPushService push,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <summary>The same announcement to the same Mini-House within this window is treated as a duplicate.</summary>
    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromMinutes(5);

    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for invalid input, NOT_FOUND when the Mini-House does not exist or is inactive,
    /// MSG10 when it belongs to another owner (BR-10).
    /// </exception>
    public async Task<AnnouncementResponse> HandleAsync(Guid ownerId, PublishAnnouncementRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The request body is required.");
        }
        if (request.MiniHouseId == Guid.Empty)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The Mini-House field is required.", "miniHouseId");
        }
        var title = NotificationRules.Required(request.Title, "title", NotificationRules.MinTitleLength, NotificationRules.MaxTitleLength, multiline: false);
        var content = NotificationRules.Required(request.Content, "content", NotificationRules.MinContentLength, NotificationRules.MaxContentLength, multiline: true);

        var miniHouseOwner = await notificationRepository.FindActiveMiniHouseOwnerAsync(request.MiniHouseId, cancellationToken)
            ?? throw BusinessException.NotFound("Mini-House");
        if (miniHouseOwner != ownerId)
        {
            // BR-10: an owner announces only to the Mini-Houses they own.
            throw new BusinessException(ErrorKind.Forbidden, "MSG10", "You do not have permission to perform this action.");
        }

        // A double-click or retry must not send the same announcement twice.
        var now = clock.GetUtcNow().UtcDateTime;
        if (await notificationRepository.AnnouncementSentSinceAsync(request.MiniHouseId, title, content, now - DuplicateWindow, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "DUPLICATE_ANNOUNCEMENT",
                $"The same announcement was already sent to this Mini-House in the last {DuplicateWindow.TotalMinutes:0} minutes.");
        }

        var recipients = await notificationRepository.ListCurrentResidentUserIdsAsync(request.MiniHouseId, cancellationToken);
        var optedOut = (await preferenceRepository.FindAsync(
                p => p.Type == NotificationType.Announcement && !p.InApp && recipients.Contains(p.UserId), cancellationToken))
            .Select(p => p.UserId)
            .ToHashSet();

        // All in-app rows are committed together; push is attempted afterwards and cannot undo the publish (CR12).
        foreach (var userId in recipients.Where(id => !optedOut.Contains(id)))
        {
            await notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), userId, NotificationType.Announcement,
                title, content, "MiniHouse", request.MiniHouseId, now), cancellationToken);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await push.PushAsync(recipients, NotificationType.Announcement, title, content, cancellationToken);

        return new AnnouncementResponse(request.MiniHouseId, title, recipients.Count, now);
    }
}
