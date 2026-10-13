using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class AiDiagnosisRepository(SmartLivingDbContext context)
    : GenericRepository<AiDiagnosis>(context), IAiDiagnosisRepository
{
}
