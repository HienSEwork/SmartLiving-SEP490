using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class NotificationPreferenceRepository(SmartLivingDbContext context)
    : GenericRepository<NotificationPreference>(context), INotificationPreferenceRepository
{
}
