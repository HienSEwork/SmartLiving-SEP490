using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceAssessmentRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceAssessment>(context), IMaintenanceAssessmentRepository
{
    public Task<MaintenanceAssessment?> GetForRequestAsync(Guid requestId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(a => a.RequestId == requestId, cancellationToken);
}
