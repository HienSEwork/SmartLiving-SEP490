using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-21 data access for <see cref="AiAnomalyAlert"/>.</summary>
public interface IAiAnomalyAlertRepository : IGenericRepository<AiAnomalyAlert>
{
}
