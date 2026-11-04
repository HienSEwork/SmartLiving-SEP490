using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-19 data access for <see cref="AppNotification"/>.</summary>
public interface INotificationRepository : IGenericRepository<AppNotification>
{
    /// <summary>Notifications of <paramref name="userId"/>, newest first (not tracked).</summary>
    Task<IReadOnlyList<AppNotification>> ListForUserAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken);

    /// <summary>Unread notifications of <paramref name="userId"/> (tracked, so they can be marked read).</summary>
    Task<IReadOnlyList<AppNotification>> ListUnreadTrackedAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Read notifications of <paramref name="userId"/> received before <paramref name="before"/> (every read one when
    /// null), tracked so they can be removed.
    /// </summary>
    Task<IReadOnlyList<AppNotification>> ListReadTrackedAsync(Guid userId, DateTime? before, CancellationToken cancellationToken);

    /// <summary>True when an announcement with the same title and content was sent to the Mini-House since <paramref name="since"/>.</summary>
    Task<bool> AnnouncementSentSinceAsync(Guid miniHouseId, string title, string content, DateTime since, CancellationToken cancellationToken);

    /// <summary>Owner of an active Mini-House, or null when it does not exist or is inactive.</summary>
    Task<Guid?> FindActiveMiniHouseOwnerAsync(Guid miniHouseId, CancellationToken cancellationToken);

    /// <summary>
    /// User accounts of the residents currently living in a Mini-House (assigned or checked-in occupancy of one of
    /// its rooms, resident linked to an account). Distinct.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListCurrentResidentUserIdsAsync(Guid miniHouseId, CancellationToken cancellationToken);
}
