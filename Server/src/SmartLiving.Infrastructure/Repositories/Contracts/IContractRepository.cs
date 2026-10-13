using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-22 data access for <see cref="RentalContract"/>.</summary>
public interface IContractRepository : IGenericRepository<RentalContract>
{
}
