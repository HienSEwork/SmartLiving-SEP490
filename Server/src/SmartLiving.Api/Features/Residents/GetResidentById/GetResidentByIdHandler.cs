using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Residents;

/// <summary>UC-22 resident detail: personal data, current room, contracts and occupancy history in the owner's scope.</summary>
public sealed class GetResidentByIdHandler(SmartLivingDbContext context, ResidentService residents)
{
    public async Task<ResidentDetailResponse> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await residents.GetManagedAsync(id, ownerId, cancellationToken);

        var stays = await (
                from o in context.Set<Occupancy>().AsNoTracking()
                join room in context.Set<Room>().AsNoTracking() on o.RoomId equals room.Id
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where o.ResidentId == id
                orderby o.CheckInDate descending, o.CreatedAt descending
                select new ResidentStayResponse(o.Id, room.RoomCode, house.Name, o.CheckInDate, o.CheckOutDate, o.IsRepresentative, o.Status))
            .ToListAsync(cancellationToken);

        var contracts = await (
                from c in context.Set<RentalContract>().AsNoTracking()
                join room in context.Set<Room>().AsNoTracking() on c.RoomId equals room.Id
                where c.ResidentId == id
                orderby c.StartDate descending
                select new ResidentContractResponse(c.Id, c.ContractNo, room.RoomCode, c.StartDate, c.EndDate, c.Status))
            .ToListAsync(cancellationToken);

        return new ResidentDetailResponse(await residents.ToResponseAsync(resident, cancellationToken), stays, contracts);
    }
}
