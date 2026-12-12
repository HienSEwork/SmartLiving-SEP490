using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-14 data access for <see cref="TechnicianInvitation"/>.</summary>
public interface ITechnicianInvitationRepository : IGenericRepository<TechnicianInvitation>
{
    /// <summary>Tracked invitation whose token hashes to <paramref name="tokenHash"/>, or null.</summary>
    Task<TechnicianInvitation?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Tracked pending invitation of the technician, or null.</summary>
    Task<TechnicianInvitation?> GetPendingForTechnicianAsync(Guid technicianId, CancellationToken cancellationToken);

    /// <summary>Tracked pending invitation of the owner to <paramref name="email"/>, or null.</summary>
    Task<TechnicianInvitation?> GetPendingForOwnerEmailAsync(Guid ownerId, string email, CancellationToken cancellationToken);

    /// <summary>Pending invitations of the owner that will create a new roster entry (expired ones included), newest first (not tracked).</summary>
    Task<IReadOnlyList<TechnicianInvitation>> ListPendingForOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Pending, unexpired invitations sent to <paramref name="email"/>, newest first (not tracked).</summary>
    Task<IReadOnlyList<TechnicianInvitation>> ListPendingForEmailAsync(string email, DateTime now, CancellationToken cancellationToken);

    /// <summary>Pending invitation of each technician that has one (not tracked).</summary>
    Task<IReadOnlyDictionary<Guid, TechnicianInvitation>> ListPendingForTechniciansAsync(IReadOnlyCollection<Guid> technicianIds,
        CancellationToken cancellationToken);
}
