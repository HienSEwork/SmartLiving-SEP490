using Microsoft.Extensions.Logging;
using SmartLiving.Infrastructure.Push;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>Push delivery after the in-app rows are saved; a failure is logged and never undoes the business action (CR12).</summary>
public sealed partial class NotificationPushService(
    INotificationPreferenceRepository preferenceRepository,
    IPushSender pushSender,
    ILogger<NotificationPushService> logger)
{
    /// <summary>Pushes to the users who did not turn push off for <paramref name="type"/>.</summary>
    public async Task PushAsync(IReadOnlyList<Guid> userIds, string type, string title, string body, CancellationToken cancellationToken)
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Push delivery of a {Type} notification to user {UserId} failed; the in-app notification is kept.")]
    private static partial void LogPushFailed(ILogger logger, Exception exception, string type, Guid userId);
}
