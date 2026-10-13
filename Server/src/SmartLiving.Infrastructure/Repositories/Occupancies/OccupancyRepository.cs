using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class OccupancyRepository(SmartLivingDbContext context)
    : GenericRepository<Occupancy>(context), IOccupancyRepository
{
}
