using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Residents;

/// <summary>A room a new resident can be added to, with how many people already live or are waiting there.</summary>
public sealed record ResidentRoomResponse(
    Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, int Capacity, int Occupants,
    decimal MonthlyPrice, bool HasRepresentative);

/// <summary>
/// Rooms in use in the owner's active Mini-Houses, for the room picker of UC-21. A room under repair is left out: nobody
/// can move in until it is back in use.
/// </summary>
public sealed class ListResidentRoomsHandler(SmartLivingDbContext context)
{
    private static readonly string[] CurrentStay = [OccupancyStatus.Assigned, OccupancyStatus.Active];

    public async Task<IReadOnlyList<ResidentRoomResponse>> HandleAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var rooms = await (
                from room in context.Set<Room>().AsNoTracking()
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where house.OwnerId == ownerId && house.Status == ActiveStatus.Active
                      && room.Status != RoomStatus.Inactive && room.Status != RoomStatus.Maintenance
                select new { room.Id, room.RoomCode, house.Name, HouseId = house.Id, room.Capacity, room.MonthlyPrice })
            .ToListAsync(cancellationToken);
        var roomIds = rooms.Select(r => r.Id).ToList();
        var stays = await context.Set<Occupancy>().AsNoTracking()
            .Where(o => roomIds.Contains(o.RoomId) && CurrentStay.Contains(o.Status))
            .Select(o => new { o.RoomId, o.IsRepresentative })
            .ToListAsync(cancellationToken);

        return rooms
            .Select(r => new ResidentRoomResponse(r.Id, r.RoomCode, r.HouseId, r.Name, r.Capacity,
                stays.Count(s => s.RoomId == r.Id), r.MonthlyPrice, stays.Any(s => s.RoomId == r.Id && s.IsRepresentative)))
            .OrderBy(r => r.MiniHouseName, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"), false))
            .ThenBy(r => r.RoomCode, StringComparer.Ordinal)
            .ToList();
    }
}
