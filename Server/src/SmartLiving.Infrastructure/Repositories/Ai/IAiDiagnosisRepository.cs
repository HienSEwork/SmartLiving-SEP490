using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public interface IAiDiagnosisRepository : IGenericRepository<AiDiagnosis>
{
    Task<IReadOnlyList<Guid>> ListResidentIdsAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AiDiagnosis>> ListDeletableAsync(IReadOnlyCollection<Guid> residentIds, DateTime? before, CancellationToken cancellationToken);

    Task<string?> FindRequestNoAsync(Guid requestId, CancellationToken cancellationToken);
}
