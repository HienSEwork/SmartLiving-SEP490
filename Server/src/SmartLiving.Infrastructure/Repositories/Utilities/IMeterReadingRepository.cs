using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-07/08 data access for <see cref="MeterReading"/>.</summary>
public interface IMeterReadingRepository : IGenericRepository<MeterReading>
{
}
