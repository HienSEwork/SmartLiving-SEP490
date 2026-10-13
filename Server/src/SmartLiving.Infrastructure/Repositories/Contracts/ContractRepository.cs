using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class ContractRepository(SmartLivingDbContext context)
    : GenericRepository<RentalContract>(context), IContractRepository
{
}
