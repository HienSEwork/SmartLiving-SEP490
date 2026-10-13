using AutoMapper;
using Microsoft.Extensions.Logging;
using SmartLiving.BLL.DTOs.Notifications;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Integrations.Push;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed partial class NotificationService(
    INotificationRepository notificationRepository,
    INotificationPreferenceRepository preferenceRepository,
    IPushSender pushSender,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IMapper mapper,
    ILogger<NotificationService> logger) : INotificationService
{
    private const int MinTitleLength = 3;
    private const int MaxTitleLength = 200;
    private const int MinContentLength = 10;
    private const int MaxContentLength = 2000;

    /// <summary>The same announcement to the same Mini-House within this window is treated as a duplicate.</summary>
    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromMinutes(5);

    /// <summary>Every notification type, in the order shown on the preferences screen.</summary>
    private static readonly string[] Types =
    [
        NotificationType.Maintenance, NotificationType.Bill, NotificationType.Payment,
        NotificationType.Contract, NotificationType.Announcement, NotificationType.System,
    ];

    public async Task<IReadOnlyList<NotificationResponse>> ListForUserAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken) =>
        mapper.Map<List<NotificationResponse>>(await notificationRepository.ListForUserAsync(userId, unreadOnly, cancellationToken));

    public async Task<UnreadCountResponse> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken) =>
        new(await notificationRepository.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken));

    public async Task<NotificationResponse> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken)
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

    public async Task<MarkAllReadResponse> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken)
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

    public async Task<IReadOnlyList<NotificationPreferenceResponse>> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var saved = (await preferenceRepository.FindAsync(p => p.UserId == userId, cancellationToken)).ToDictionary(p => p.Type);
        return Types.Select(type => saved.TryGetValue(type, out var p)
                ? new NotificationPreferenceResponse(type, p.InApp, p.Push, p.Email)
                : Default(type))
            .ToList();
    }

    public async Task<IReadOnlyList<NotificationPreferenceResponse>> UpdatePreferencesAsync(
        Guid userId, UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken)
    {
        if (request?.Preferences is not { Count: > 0 } items)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The preferences field is required.", "preferences");
        }
        if (items.Count > Types.Length)
        {
            throw Invalid("preferences", $"At most {Types.Length} preferences can be sent.");
        }
        var changes = new Dictionary<string, NotificationPreferenceItem>();
        foreach (var item in items)
        {
            if (item is null)
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", "Every preference must have a type and its channels.", "preferences");
            }
            var type = Types.FirstOrDefault(t => string.Equals(t, item.Type?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw Invalid("type", $"Unknown notification type. Allowed: {string.Join(", ", Types)}.");
            if (!changes.TryAdd(type, item))
            {
                throw Invalid("type", $"The type {type} appears more than once.");
            }
            if (type == NotificationType.System && !item.InApp)
            {
                // Account and security messages must always reach the user somewhere.
                throw Invalid("inApp", "System notifications are always shown in the app and cannot be turned off.");
            }
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var saved = (await preferenceRepository.FindAsync(p => p.UserId == userId, cancellationToken)).ToDictionary(p => p.Type);
        foreach (var (type, item) in changes)
        {
            if (saved.TryGetValue(type, out var preference))
            {
                preference.Update(item.InApp, item.Push, item.Email, now);
                preferenceRepository.Update(preference);
            }
            else
            {
                await preferenceRepository.AddAsync(new NotificationPreference(userId, type, item.InApp, item.Push, item.Email, now), cancellationToken);
            }
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetPreferencesAsync(userId, cancellationToken);
    }

    public async Task<AnnouncementResponse> PublishAnnouncementAsync(Guid ownerId, PublishAnnouncementRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The request body is required.");
        }
        if (request.MiniHouseId == Guid.Empty)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The Mini-House field is required.", "miniHouseId");
        }
        var title = Required(request.Title, "title", MinTitleLength, MaxTitleLength, multiline: false);
        var content = Required(request.Content, "content", MinContentLength, MaxContentLength, multiline: true);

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
        await PushAsync(recipients, NotificationType.Announcement, title, content, cancellationToken);

        return new AnnouncementResponse(request.MiniHouseId, title, recipients.Count, now);
    }

    public async Task NotifyAsync(Guid userId, string type, string title, string content, string? referenceType, Guid? referenceId,
        CancellationToken cancellationToken)
    {
        // Programming errors of the calling feature, not user input.
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A recipient is required.", nameof(userId));
        }
        if (!Types.Contains(type))
        {
            throw new ArgumentException($"Unknown notification type '{type}'.", nameof(type));
        }
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("A notification needs a title and a content.", string.IsNullOrWhiteSpace(title) ? nameof(title) : nameof(content));
        }

        var preferences = await preferenceRepository.FindAsync(p => p.UserId == userId && p.Type == type, cancellationToken);
        if (preferences.Count == 0 || preferences[0].InApp)
        {
            await notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), userId, type,
                Truncate(title, MaxTitleLength), Truncate(content, MaxContentLength), referenceType, referenceId,
                clock.GetUtcNow().UtcDateTime), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        await PushAsync([userId], type, title, content, cancellationToken);
    }

    // ------------------------------------------------------------------ helpers

    private static NotificationPreferenceResponse Default(string type) => new(type, InApp: true, Push: true, Email: false);

    /// <summary>Pushes to the users who did not turn push off; failures are logged, never thrown.</summary>
    private async Task PushAsync(IReadOnlyList<Guid> userIds, string type, string title, string body, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return;
        }
        var pushOff = (await preferenceRepository.FindAsync(
                p => p.Type == type && !p.Push && userIds.Contains(p.UserId), cancellationToken))
            .Select(p => p.UserId)
            .ToHashSet();
        foreach (var userId in userIds.Where(id => !pushOff.Contains(id)))
        {
            try
            {
                await pushSender.SendAsync(userId, title, body, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogPushFailed(logger, exception, type, userId);
            }
        }
    }

    /// <summary>Trimmed text of <paramref name="minLength"/>-<paramref name="maxLength"/> characters without control characters
    /// (line breaks and tabs are allowed only when <paramref name="multiline"/>).</summary>
    private static string Required(string? value, string field, int minLength, int maxLength, bool multiline)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", $"The {field} field is required.", field);
        }
        var trimmed = value.Trim();
        if (trimmed.Length < minLength || trimmed.Length > maxLength)
        {
            throw Invalid(field, $"The {field} must be {minLength}-{maxLength} characters.");
        }
        if (trimmed.Any(c => char.IsControl(c) && !(multiline && c is '\n' or '\r' or '\t')))
        {
            throw Invalid(field, multiline
                ? $"The {field} contains characters that are not allowed."
                : $"The {field} must be a single line.");
        }
        return trimmed;
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];

    private static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "MSG03", message, field);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Push delivery of a {Type} notification to user {UserId} failed; the in-app notification is kept.")]
    private static partial void LogPushFailed(ILogger logger, Exception exception, string type, Guid userId);

    public Task EnqueueSystemAsync(Guid userId, string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken) =>
        notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), userId, NotificationType.System,
            title, content, referenceType, referenceId, clock.GetUtcNow().UtcDateTime), cancellationToken);
}
