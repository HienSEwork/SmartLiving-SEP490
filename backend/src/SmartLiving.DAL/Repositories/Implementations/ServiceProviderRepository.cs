using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class ServiceProviderRepository(SmartLivingDbContext context)
    : GenericRepository<ServiceProvider>(context), IServiceProviderRepository
{
}
