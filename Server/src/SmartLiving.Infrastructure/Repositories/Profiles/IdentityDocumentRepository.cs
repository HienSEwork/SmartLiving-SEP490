using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class IdentityDocumentRepository(SmartLivingDbContext context)
    : GenericRepository<IdentityDocument>(context), IIdentityDocumentRepository
{
}
