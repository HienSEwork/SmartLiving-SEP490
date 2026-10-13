using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-10 data access for <see cref="MaintenanceAttachment"/>.</summary>
public interface IMaintenanceAttachmentRepository : IGenericRepository<MaintenanceAttachment>
{
}
