using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MonthlyDueRepository(SmartLivingDbContext context)
    : GenericRepository<MonthlyDue>(context), IMonthlyDueRepository
{
}
