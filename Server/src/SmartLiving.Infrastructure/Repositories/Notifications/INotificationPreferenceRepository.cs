using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-19 data access for <see cref="NotificationPreference"/>.</summary>
public interface INotificationPreferenceRepository : IGenericRepository<NotificationPreference>
{
}
