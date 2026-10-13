using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class UtilityTariffRepository(SmartLivingDbContext context)
    : GenericRepository<UtilityTariff>(context), IUtilityTariffRepository
{
}
