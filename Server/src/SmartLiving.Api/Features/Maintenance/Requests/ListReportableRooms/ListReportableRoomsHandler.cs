using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Room a resident may report an issue for (UC-45, BR-31).</summary>
public sealed record ReportableRoomResponse(
    Guid RoomId, string RoomCode, int? Floor, Guid MiniHouseId, string MiniHouseName, string Address);

public sealed class ListReportableRoomsHandler(
    IResidentRepository residentRepository,
    IOccupancyRepository occupancyRepository,
    IRoomRepository roomRepository,
    IMiniHouseRepository miniHouseRepository)
{
    /// <summary>Rooms with an active occupancy of the signed-in resident, ordered by Mini-House and room code; empty when there is none.</summary>
    public async Task<IReadOnlyList<ReportableRoomResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        var residentIds = (await residentRepository.FindAsync(r => r.UserId == actor.UserId && r.Status == ActiveStatus.Active, cancellationToken))
            .Select(r => r.Id)
            .ToList();
        if (residentIds.Count == 0)
        {
            return [];
        }
        var roomIds = (await occupancyRepository.FindAsync(o => residentIds.Contains(o.ResidentId) && o.Status == OccupancyStatus.Active, cancellationToken))
            .Select(o => o.RoomId)
            .Distinct()
            .ToList();
        if (roomIds.Count == 0)
        {
            return [];
        }
        var rooms = await roomRepository.FindAsync(r => roomIds.Contains(r.Id), cancellationToken);
        var houseIds = rooms.Select(r => r.MiniHouseId).Distinct().ToList();
        var houses = (await miniHouseRepository.FindAsync(h => houseIds.Contains(h.Id), cancellationToken)).ToDictionary(h => h.Id);

        return rooms
            .Where(r => houses.ContainsKey(r.MiniHouseId))
            .Select(r => new ReportableRoomResponse(r.Id, r.RoomCode, r.Floor, r.MiniHouseId, houses[r.MiniHouseId].Name,
                houses[r.MiniHouseId].Address))
            .OrderBy(r => r.MiniHouseName, StringComparer.CurrentCulture)
            .ThenBy(r => r.RoomCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
