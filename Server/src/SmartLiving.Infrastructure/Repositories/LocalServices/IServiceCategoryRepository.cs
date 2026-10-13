using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-18 data access for <see cref="ServiceCategory"/>.</summary>
public interface IServiceCategoryRepository : IGenericRepository<ServiceCategory>
{
}
