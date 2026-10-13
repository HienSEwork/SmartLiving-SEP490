using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class LocalServiceRepository(SmartLivingDbContext context)
    : GenericRepository<LocalService>(context), ILocalServiceRepository
{
}
