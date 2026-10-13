using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-18 data access for <see cref="LocalService"/>.</summary>
public interface ILocalServiceRepository : IGenericRepository<LocalService>
{
}
