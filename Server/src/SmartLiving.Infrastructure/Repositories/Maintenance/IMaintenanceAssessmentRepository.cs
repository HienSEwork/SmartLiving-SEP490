using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-13 data access for <see cref="MaintenanceAssessment"/>.</summary>
public interface IMaintenanceAssessmentRepository : IGenericRepository<MaintenanceAssessment>
{
    /// <summary>The assessment of a request (tracked, so it can be changed and saved).</summary>
    Task<MaintenanceAssessment?> GetForRequestAsync(Guid requestId, CancellationToken cancellationToken);
}
