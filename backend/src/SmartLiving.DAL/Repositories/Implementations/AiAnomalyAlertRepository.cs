using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class AiAnomalyAlertRepository(SmartLivingDbContext context)
    : GenericRepository<AiAnomalyAlert>(context), IAiAnomalyAlertRepository
{
}
