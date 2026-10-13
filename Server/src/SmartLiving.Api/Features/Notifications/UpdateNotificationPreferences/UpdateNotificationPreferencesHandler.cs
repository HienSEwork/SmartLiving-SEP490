using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class UpdateNotificationPreferencesHandler(
    INotificationPreferenceRepository preferenceRepository,
    GetNotificationPreferencesHandler getPreferences,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <exception cref="BusinessException">MSG02 / MSG03 when the list is empty, a type is unknown or repeated.</exception>
    public async Task<IReadOnlyList<NotificationPreferenceResponse>> HandleAsync(
        Guid userId, UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken)
    {
        var types = NotificationRules.Types;
        if (request?.Preferences is not { Count: > 0 } items)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The preferences field is required.", "preferences");
        }
        if (items.Count > types.Length)
        {
            throw NotificationRules.Invalid("preferences", $"At most {types.Length} preferences can be sent.");
        }
        var changes = new Dictionary<string, NotificationPreferenceItem>();
        foreach (var item in items)
        {
            if (item is null)
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", "Every preference must have a type and its channels.", "preferences");
            }
            var type = types.FirstOrDefault(t => string.Equals(t, item.Type?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw NotificationRules.Invalid("type", $"Unknown notification type. Allowed: {string.Join(", ", types)}.");
            if (!changes.TryAdd(type, item))
            {
                throw NotificationRules.Invalid("type", $"The type {type} appears more than once.");
            }
            if (type == NotificationType.System && !item.InApp)
            {
                // Account and security messages must always reach the user somewhere.
                throw NotificationRules.Invalid("inApp", "System notifications are always shown in the app and cannot be turned off.");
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
        return await getPreferences.HandleAsync(userId, cancellationToken);
    }
}
