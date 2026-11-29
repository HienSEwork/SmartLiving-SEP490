using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

public sealed class UpdateRoomHandler(IRoomRepository roomRepository, RoomAccessService access, IMapper mapper, TimeProvider clock)
{
    public async Task<RoomResponse> HandleAsync(Guid id, UpdateRoomRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var room = await access.GetManagedRoomAsync(id, actorId, isAdmin, cancellationToken);
        RoomValidation.Validate(request.RoomCode, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            request.ElectricMeterCode, request.WaterMeterCode, request.Description);
        if (request.Status is not (RoomStatus.Vacant or RoomStatus.Maintenance or RoomStatus.Occupied))
        {
            throw RoomValidation.Invalid("status", "Trạng thái phòng không hợp lệ.");
        }
        var usage = await roomRepository.GetUsageAsync(id, cancellationToken);
        if (request.Capacity < usage.CurrentResidents)
        {
            throw RoomValidation.Invalid("capacity", "Sức chứa không được thấp hơn số cư dân đang được bố trí trong phòng.");
        }
        // Occupied is maintained by occupancy, never manually created or cleared here.
        if ((room.Status == RoomStatus.Occupied && request.Status != RoomStatus.Occupied)
            || (room.Status != RoomStatus.Occupied && request.Status == RoomStatus.Occupied)
            || (usage.CurrentResidents > 0 && request.Status != room.Status))
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_STATUS_MANAGED", "Trạng thái phòng có cư dân phải được cập nhật qua luồng nhận/trả phòng.", "status");
        }
        var code = request.RoomCode.Trim().ToUpperInvariant();
        await access.EnsureUniqueCodeAsync(room.MiniHouseId, code, id, cancellationToken);
        await access.EnsureMetersAvailableAsync(request.ElectricMeterCode, request.WaterMeterCode, id, cancellationToken);
        room.UpdateDetails(code, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            RoomValidation.Clean(request.ElectricMeterCode), RoomValidation.Clean(request.WaterMeterCode),
            RoomValidation.Clean(request.Description), request.Status, clock.GetUtcNow().UtcDateTime);
        await access.SaveAsync(cancellationToken);
        return mapper.Map<RoomResponse>(room);
    }
}
