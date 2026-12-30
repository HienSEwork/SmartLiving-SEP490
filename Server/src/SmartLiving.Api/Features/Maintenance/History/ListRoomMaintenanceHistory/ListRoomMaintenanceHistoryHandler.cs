using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class ListRoomMaintenanceHistoryHandler(
    IMaintenanceRequestRepository requestRepository,
    IRoomRepository roomRepository,
    IMiniHouseRepository miniHouseRepository,
    IResidentRepository residentRepository,
    IOccupancyRepository occupancyRepository,
    ITechnicianRepository technicianRepository,
    IMapper mapper)
{
    /// <summary>
    /// Records of one room, optionally of one equipment category, with issue description and outcome, so recurring
    /// problems can be spotted. The list carries no resident names, so other occupants are not exposed.
    /// </summary>
    /// <exception cref="BusinessException">NOT_FOUND when the room is outside the caller's scope (BR-05), MSG03 category too long.</exception>
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> HandleAsync(Actor actor, Guid roomId,
        string? category, CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdAsync(roomId, cancellationToken) ?? throw BusinessException.NotFound("room");
        if (!await CanViewRoomAsync(actor, room, cancellationToken))
        {
            throw BusinessException.NotFound("room");
        }
        var filter = new MaintenanceRequestFilter { RoomId = roomId, Category = MaintenanceRules.Optional(category, "category", 50) };
        var rows = await requestRepository.SearchAsync(filter, cancellationToken);
        var items = mapper.Map<List<MaintenanceHistoryItemResponse>>(rows);
        if (actor.Role != AppRoles.Resident)
        {
            return items;
        }

        // The description is free text that can hold personal details: a resident reads only the ones they wrote.
        var own = (await residentRepository.FindAsync(r => r.UserId == actor.UserId, cancellationToken)).Select(r => r.Id).ToHashSet();
        var ownRequests = rows.Where(r => own.Contains(r.ResidentId)).Select(r => r.Id).ToHashSet();
        return items.Select(i => ownRequests.Contains(i.Id) ? i : i with { Description = "" }).ToList();
    }

    /// <summary>
    /// BR-05: administrators; the owner of the Mini-House; a resident who currently occupies the room; a technician who
    /// has been assigned work in the room.
    /// </summary>
    private async Task<bool> CanViewRoomAsync(Actor actor, Room room, CancellationToken cancellationToken)
    {
        switch (actor.Role)
        {
            case AppRoles.Admin:
                return true;
            case AppRoles.Owner:
                var house = await miniHouseRepository.GetByIdAsync(room.MiniHouseId, cancellationToken);
                return house is not null && house.OwnerId == actor.UserId;
            case AppRoles.Resident:
                var residentIds = (await residentRepository.FindAsync(r => r.UserId == actor.UserId && r.Status == ActiveStatus.Active, cancellationToken))
                    .Select(r => r.Id)
                    .ToList();
                return residentIds.Count > 0 && await occupancyRepository.AnyAsync(
                    o => o.RoomId == room.Id && residentIds.Contains(o.ResidentId) && o.Status == OccupancyStatus.Active, cancellationToken);
            case AppRoles.Technician:
                var mine = (await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken)).Select(t => t.Id).ToList();
                return mine.Count > 0 && (await requestRepository.SearchAsync(
                    new MaintenanceRequestFilter { RoomId = room.Id, TechnicianIds = mine }, cancellationToken)).Count > 0;
            default:
                return false;
        }
    }
}
