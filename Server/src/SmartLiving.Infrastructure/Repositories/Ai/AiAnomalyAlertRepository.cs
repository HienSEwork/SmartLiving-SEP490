using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class AiAnomalyAlertRepository(SmartLivingDbContext context)
    : GenericRepository<AiAnomalyAlert>(context), IAiAnomalyAlertRepository
{
}
