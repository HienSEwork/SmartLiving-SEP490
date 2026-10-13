using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-20 data access for <see cref="Role"/>.</summary>
public interface IRoleRepository : IGenericRepository<Role>
{
}
