using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-12 data access for <see cref="TechnicianBusyTime"/>.</summary>
public interface ITechnicianBusyTimeRepository : IGenericRepository<TechnicianBusyTime>
{
    /// <summary>Busy times of the login that overlap the range (touching ends do not count), earliest first (not tracked).</summary>
    Task<IReadOnlyList<TechnicianBusyTime>> ListOverlappingAsync(Guid userId, DateTime after, DateTime before, CancellationToken cancellationToken);
}
