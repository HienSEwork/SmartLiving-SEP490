using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-06 data access for <see cref="Occupancy"/>.</summary>
public interface IOccupancyRepository : IGenericRepository<Occupancy>
{
}
