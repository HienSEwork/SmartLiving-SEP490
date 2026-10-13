using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MiniHouseDocumentRepository(SmartLivingDbContext context)
    : GenericRepository<MiniHouseDocument>(context), IMiniHouseDocumentRepository
{
}
