using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

public sealed class CreateRoomHandler(IRoomRepository roomRepository, RoomAccessService access, IMapper mapper, TimeProvider clock)
{
    public async Task<RoomResponse> HandleAsync(CreateRoomRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        await access.AuthorizeHouseAsync(request.MiniHouseId, actorId, isAdmin, cancellationToken);
        RoomValidation.Validate(request.RoomCode, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            request.ElectricMeterCode, request.WaterMeterCode, request.Description);
        var code = request.RoomCode.Trim().ToUpperInvariant();
        await access.EnsureUniqueCodeAsync(request.MiniHouseId, code, null, cancellationToken);
        await access.EnsureMetersAvailableAsync(request.ElectricMeterCode, request.WaterMeterCode, null, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var room = new Room(Guid.NewGuid(), request.MiniHouseId, code, request.Floor, request.Area, request.MonthlyPrice, request.Capacity, now);
        room.UpdateDetails(code, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            RoomValidation.Clean(request.ElectricMeterCode), RoomValidation.Clean(request.WaterMeterCode),
            RoomValidation.Clean(request.Description), RoomStatus.Vacant, now);
        await roomRepository.AddAsync(room, cancellationToken);
        await access.SaveAsync(cancellationToken);
        return mapper.Map<RoomResponse>(room);
    }
}
