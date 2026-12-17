using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-103 contracts of the owner's Mini-Houses only (BR-05), newest first.</summary>
public sealed class ListContractsHandler(SmartLivingDbContext context, ContractService contracts)
{
    public async Task<IReadOnlyList<ContractResponse>> HandleAsync(ListContractsQuery query, Guid ownerId, CancellationToken cancellationToken)
    {
        var rows = from c in context.Set<RentalContract>().AsNoTracking()
                   join house in context.Set<MiniHouse>().AsNoTracking() on c.MiniHouseId equals house.Id
                   join room in context.Set<Room>().AsNoTracking() on c.RoomId equals room.Id
                   join resident in context.Set<Resident>().AsNoTracking() on c.ResidentId equals resident.Id
                   where house.OwnerId == ownerId
                   select new { c, house, room, resident };

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            rows = rows.Where(x => x.c.Status == status);
        }
        if (query.MiniHouseId is { } houseId) rows = rows.Where(x => x.c.MiniHouseId == houseId);
        if (query.RoomId is { } roomId) rows = rows.Where(x => x.c.RoomId == roomId);
        if (query.ResidentId is { } residentId) rows = rows.Where(x => x.c.ResidentId == residentId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // %, _ and [ typed by the user are plain characters.
            var pattern = $"%{query.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[")}%";
            rows = rows.Where(x => EF.Functions.Like(x.c.ContractNo, pattern, "\\")
                || EF.Functions.Like(x.room.RoomCode, pattern, "\\")
                || EF.Functions.Like(x.resident.FullName, pattern, "\\"));
        }

        var list = await rows.OrderByDescending(x => x.c.CreatedAt).ToListAsync(cancellationToken);
        var holderLeft = await contracts.HolderLeftAsync(list.Where(x => x.c.Status == ContractStatus.Active).Select(x => x.c.Id).ToList(), cancellationToken);
        return list.Select(x => ContractService.ToResponse(x.c, x.room, x.house, x.resident) with { HolderLeft = holderLeft.Contains(x.c.Id) }).ToList();
    }
}
