using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class AuditLogRepository(SmartLivingDbContext context)
    : GenericRepository<AuditLog>(context), IAuditLogRepository
{
}
