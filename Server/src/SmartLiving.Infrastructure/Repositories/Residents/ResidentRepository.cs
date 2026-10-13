using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class ResidentRepository(SmartLivingDbContext context)
    : GenericRepository<Resident>(context), IResidentRepository
{
}
