using Microsoft.EntityFrameworkCore;
using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class NotificationRepository(SmartLivingDbContext context)
    : GenericRepository<AppNotification>(context), INotificationRepository
{
    public async Task<IReadOnlyList<AppNotification>> ListForUserAsync(Guid userId, bool unreadOnly, CancellationToken cancellationToken) =>
        await Set.AsNoTracking()
            .Where(n => n.UserId == userId && (!unreadOnly || !n.IsRead))
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AppNotification>> ListUnreadTrackedAsync(Guid userId, CancellationToken cancellationToken) =>
        await Set.Where(n => n.UserId == userId && !n.IsRead).ToListAsync(cancellationToken);

    public Task<bool> AnnouncementSentSinceAsync(Guid miniHouseId, string title, string content, DateTime since, CancellationToken cancellationToken) =>
        Set.AnyAsync(n => n.Type == NotificationType.Announcement && n.ReferenceType == "MiniHouse" && n.ReferenceId == miniHouseId
                          && n.Title == title && n.Content == content && n.CreatedAt >= since, cancellationToken);

    public Task<Guid?> FindActiveMiniHouseOwnerAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        Context.Set<MiniHouse>().AsNoTracking()
            .Where(m => m.Id == miniHouseId && m.Status == ActiveStatus.Active)
            .Select(m => (Guid?)m.OwnerId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListCurrentResidentUserIdsAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        await (from room in Context.Set<Room>()
               join occupancy in Context.Set<Occupancy>() on room.Id equals occupancy.RoomId
               join resident in Context.Set<Resident>() on occupancy.ResidentId equals resident.Id
               where room.MiniHouseId == miniHouseId
                     && (occupancy.Status == OccupancyStatus.Assigned || occupancy.Status == OccupancyStatus.Active)
                     && resident.UserId != null
               select resident.UserId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
}
