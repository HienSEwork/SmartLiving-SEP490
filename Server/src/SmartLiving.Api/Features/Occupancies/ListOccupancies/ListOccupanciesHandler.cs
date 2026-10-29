using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class ListOccupanciesHandler(SmartLivingDbContext context)
{
    public async Task<IReadOnlyList<OccupancyResponse>> HandleAsync(
        ListOccupanciesQuery query,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var baseQuery = from occ in context.Set<Occupancy>().AsNoTracking()
                        join room in context.Set<Room>().AsNoTracking() on occ.RoomId equals room.Id
                        join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                        join res in context.Set<Resident>().AsNoTracking() on occ.ResidentId equals res.Id into resGroup
                        from resident in resGroup.DefaultIfEmpty()
                        select new { occ, room, house, resident };

        if (!isAdmin)
        {
            baseQuery = baseQuery.Where(x => x.house.OwnerId == actorId);
        }

        if (query.MiniHouseId.HasValue && query.MiniHouseId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(x => x.house.Id == query.MiniHouseId.Value);
        }

        if (query.RoomId.HasValue && query.RoomId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(x => x.room.Id == query.RoomId.Value);
        }

        if (query.ResidentId.HasValue && query.ResidentId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(x => x.occ.ResidentId == query.ResidentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var normalizedStatus = query.Status.Trim();
            baseQuery = baseQuery.Where(x => x.occ.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            baseQuery = baseQuery.Where(x =>
                x.room.RoomCode.Contains(search)
                || (x.resident != null && (
                    x.resident.FullName.Contains(search)
                    || (x.resident.Phone != null && x.resident.Phone.Contains(search))
                    || x.resident.IdentityNo.Contains(search)))
                || x.house.Name.Contains(search));
        }

        var results = await baseQuery
            .OrderByDescending(x => x.occ.CreatedAt)
            .ToListAsync(cancellationToken);

        return results.Select(x => x.occ.ToResponse(x.room, x.house, x.resident)).ToList();
    }
}
