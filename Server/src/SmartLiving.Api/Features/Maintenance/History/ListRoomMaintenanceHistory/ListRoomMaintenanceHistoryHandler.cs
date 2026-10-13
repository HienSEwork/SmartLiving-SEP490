using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class ListRoomMaintenanceHistoryHandler(
    IMaintenanceRequestRepository requestRepository, IRoomRepository roomRepository, IMiniHouseRepository miniHouseRepository, IMapper mapper)
{
    /// <summary>Records of one room, optionally of one equipment category, with issue description and outcome.</summary>
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> HandleAsync(Actor actor, Guid roomId,
        string? category, CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdAsync(roomId, cancellationToken) ?? throw BusinessException.NotFound("room");
        if (actor.Role != AppRoles.Admin)
        {
            var house = await miniHouseRepository.GetByIdAsync(room.MiniHouseId, cancellationToken);
            if (house is null || house.OwnerId != actor.UserId)
            {
                throw BusinessException.NotFound("room");
            }
        }
        var filter = new MaintenanceRequestFilter { RoomId = roomId, Category = MaintenanceRules.Optional(category, "category", 50) };
        return mapper.Map<List<MaintenanceHistoryItemResponse>>(await requestRepository.SearchAsync(filter, cancellationToken));
    }
}
