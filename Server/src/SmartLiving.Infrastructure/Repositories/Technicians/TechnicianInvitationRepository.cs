using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class TechnicianInvitationRepository(SmartLivingDbContext context)
    : GenericRepository<TechnicianInvitation>(context), ITechnicianInvitationRepository
{
    public Task<TechnicianInvitation?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken);

    public Task<TechnicianInvitation?> GetPendingForTechnicianAsync(Guid technicianId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(i => i.TechnicianId == technicianId && i.Status == InvitationStatus.Pending, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, TechnicianInvitation>> ListPendingForTechniciansAsync(
        IReadOnlyCollection<Guid> technicianIds, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(i => technicianIds.Contains(i.TechnicianId) && i.Status == InvitationStatus.Pending)
            .ToDictionaryAsync(i => i.TechnicianId, cancellationToken);
}
