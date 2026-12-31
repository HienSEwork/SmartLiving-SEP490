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

    public Task<TechnicianInvitation?> GetPendingForOwnerEmailAsync(Guid ownerId, string email, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(i => i.OwnerId == ownerId && i.Email == email && i.Status == InvitationStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<TechnicianInvitation>> ListPendingForOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(i => i.OwnerId == ownerId && i.TechnicianId == null && i.Status == InvitationStatus.Pending)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TechnicianInvitation>> ListPendingForEmailAsync(string email, DateTime now,
        CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(i => i.Email == email && i.Status == InvitationStatus.Pending && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, TechnicianInvitation>> ListPendingForTechniciansAsync(
        IReadOnlyCollection<Guid> technicianIds, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(i => i.TechnicianId != null && technicianIds.Contains(i.TechnicianId.Value) && i.Status == InvitationStatus.Pending)
            .ToDictionaryAsync(i => i.TechnicianId!.Value, cancellationToken);
}
