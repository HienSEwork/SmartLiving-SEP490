using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceAttachmentRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceAttachment>(context), IMaintenanceAttachmentRepository
{
}
