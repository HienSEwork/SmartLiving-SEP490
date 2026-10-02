using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class MonthlyDueRepository(SmartLivingDbContext context)
    : GenericRepository<MonthlyDue>(context), IMonthlyDueRepository
{
}
