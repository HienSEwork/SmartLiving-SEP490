using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-13 data access for <see cref="MaintenanceAssessment"/>.</summary>
public interface IMaintenanceAssessmentRepository : IGenericRepository<MaintenanceAssessment>
{
}
