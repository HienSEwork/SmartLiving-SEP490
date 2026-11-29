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
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng gửi cài đặt thông báo.", "preferences");
        }
        if (items.Count > types.Length)
        {
            throw NotificationRules.Invalid("preferences", $"Chỉ được gửi tối đa {types.Length} cài đặt.");
        }
        var changes = new Dictionary<string, NotificationPreferenceItem>();
        foreach (var item in items)
        {
            if (item is null)
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", "Mỗi cài đặt phải có loại thông báo và kênh nhận.", "preferences");
            }
            var type = types.FirstOrDefault(t => string.Equals(t, item.Type?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw NotificationRules.Invalid("type", $"Unknown notification type. Allowed: {string.Join(", ", types)}.");
            if (!changes.TryAdd(type, item))
            {
                throw NotificationRules.Invalid("type", $"Loại {type} bị lặp lại.");
            }
            if (NotificationRules.IsAlwaysInApp(type) && !item.InApp)
            {
                // BR-43: account, security and payment messages must always reach the user in the application.
                throw NotificationRules.Invalid("inApp", "Thông báo hệ thống và thanh toán luôn hiển thị trong ứng dụng, không thể tắt.");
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
