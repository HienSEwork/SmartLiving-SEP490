using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-17 data access for <see cref="ServiceProvider"/>.</summary>
public interface IServiceProviderRepository : IGenericRepository<ServiceProvider>
{
}
