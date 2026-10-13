using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceAssessmentRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceAssessment>(context), IMaintenanceAssessmentRepository
{
}
