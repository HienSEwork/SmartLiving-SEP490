using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class AiDiagnosisRepository(SmartLivingDbContext context)
    : GenericRepository<AiDiagnosis>(context), IAiDiagnosisRepository
{
    public async Task<IReadOnlyList<Guid>> ListResidentIdsAsync(Guid userId, CancellationToken cancellationToken) =>
        await Context.Set<Resident>().AsNoTracking().Where(r => r.UserId == userId).Select(r => r.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AiDiagnosis>> ListDeletableAsync(IReadOnlyCollection<Guid> residentIds, DateTime? before,
        CancellationToken cancellationToken) =>
        await Set.Where(d => residentIds.Contains(d.ResidentId) && d.RequestId == null && (before == null || d.CreatedAt < before))
            .ToListAsync(cancellationToken);

    public Task<string?> FindRequestNoAsync(Guid requestId, CancellationToken cancellationToken) =>
        Context.Set<MaintenanceRequest>().AsNoTracking().Where(r => r.Id == requestId).Select(r => (string?)r.RequestNo)
            .FirstOrDefaultAsync(cancellationToken);
}
