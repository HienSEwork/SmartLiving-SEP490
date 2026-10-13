using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MeterReadingRepository(SmartLivingDbContext context)
    : GenericRepository<MeterReading>(context), IMeterReadingRepository
{
}
