using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Notifications;

public sealed class GetNotificationPreferencesHandler(INotificationPreferenceRepository preferenceRepository)
{
    /// <summary>Saved channels per type, or the defaults for types never configured.</summary>
    public async Task<IReadOnlyList<NotificationPreferenceResponse>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var saved = (await preferenceRepository.FindAsync(p => p.UserId == userId, cancellationToken)).ToDictionary(p => p.Type);
        return NotificationRules.Types.Select(type => saved.TryGetValue(type, out var p)
                ? new NotificationPreferenceResponse(type, p.InApp || NotificationRules.IsAlwaysInApp(type), p.Push, p.Email)
                : NotificationRules.Default(type))
            .ToList();
    }
}
