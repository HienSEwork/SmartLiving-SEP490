using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class RoleRepository(SmartLivingDbContext context)
    : GenericRepository<Role>(context), IRoleRepository
{
}
