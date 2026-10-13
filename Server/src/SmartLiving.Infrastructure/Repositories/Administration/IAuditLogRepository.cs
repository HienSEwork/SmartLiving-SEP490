using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-20 data access for <see cref="AuditLog"/>.</summary>
public interface IAuditLogRepository : IGenericRepository<AuditLog>
{
}
