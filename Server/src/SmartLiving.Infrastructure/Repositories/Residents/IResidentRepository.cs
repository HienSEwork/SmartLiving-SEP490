using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-05 data access for <see cref="Resident"/>.</summary>
public interface IResidentRepository : IGenericRepository<Resident>
{
}
