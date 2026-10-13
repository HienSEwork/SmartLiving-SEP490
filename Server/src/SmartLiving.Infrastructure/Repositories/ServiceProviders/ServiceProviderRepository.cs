using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class ServiceProviderRepository(SmartLivingDbContext context)
    : GenericRepository<ServiceProvider>(context), IServiceProviderRepository
{
}
