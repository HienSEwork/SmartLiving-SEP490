using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class ServiceCategoryRepository(SmartLivingDbContext context)
    : GenericRepository<ServiceCategory>(context), IServiceCategoryRepository
{
}
