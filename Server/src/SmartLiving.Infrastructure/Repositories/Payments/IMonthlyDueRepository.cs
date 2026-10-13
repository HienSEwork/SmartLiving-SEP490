using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-23 data access for <see cref="MonthlyDue"/>.</summary>
public interface IMonthlyDueRepository : IGenericRepository<MonthlyDue>
{
}
