using AutoMapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.BLL.DTOs.Rooms;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class RoomService(IRoomRepository roomRepository, IUnitOfWork unitOfWork,
    IMapper mapper, TimeProvider clock) : IRoomService
{
    public async Task<IReadOnlyList<RoomHouseResponse>> ListHousesAsync(Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var houses = await roomRepository.ListHousesAsync(actorId, isAdmin, cancellationToken);
        return houses.Select(h => new RoomHouseResponse(h.Id, h.Name)).ToList();
    }

    public async Task<IReadOnlyList<RoomResponse>> ListAsync(Guid actorId, bool isAdmin, Guid? miniHouseId, CancellationToken cancellationToken)
    {
        if (miniHouseId.HasValue)
        {
            await AuthorizeHouseAsync(miniHouseId.Value, actorId, isAdmin, cancellationToken);
        }
        return mapper.Map<List<RoomResponse>>(await roomRepository.ListManagedAsync(actorId, isAdmin, miniHouseId, cancellationToken));
    }

    public async Task<RoomResponse> GetByIdAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken) =>
        mapper.Map<RoomResponse>(await ManagedRoomAsync(id, actorId, isAdmin, cancellationToken));

    public async Task<RoomResponse> CreateAsync(CreateRoomRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        await AuthorizeHouseAsync(request.MiniHouseId, actorId, isAdmin, cancellationToken);
        Validate(request.RoomCode, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            request.ElectricMeterCode, request.WaterMeterCode, request.Description);
        var code = request.RoomCode.Trim().ToUpperInvariant();
        await EnsureUniqueAsync(request.MiniHouseId, code, null, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var room = new Room(Guid.NewGuid(), request.MiniHouseId, code, request.Floor, request.Area, request.MonthlyPrice, request.Capacity, now);
        room.UpdateDetails(code, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            Clean(request.ElectricMeterCode), Clean(request.WaterMeterCode), Clean(request.Description), RoomStatus.Vacant, now);
        await roomRepository.AddAsync(room, cancellationToken);
        await SaveAsync(cancellationToken);
        return mapper.Map<RoomResponse>(room);
    }

    public async Task<RoomResponse> UpdateAsync(Guid id, UpdateRoomRequest request, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var room = await ManagedRoomAsync(id, actorId, isAdmin, cancellationToken);
        Validate(request.RoomCode, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            request.ElectricMeterCode, request.WaterMeterCode, request.Description);
        if (request.Status is not (RoomStatus.Vacant or RoomStatus.Maintenance or RoomStatus.Occupied))
        {
            throw Invalid("status", "Trạng thái phòng không hợp lệ.");
        }
        var usage = await roomRepository.GetUsageAsync(id, cancellationToken);
        if (request.Capacity < usage.CurrentResidents)
        {
            throw Invalid("capacity", "Sức chứa không được thấp hơn số cư dân đang được bố trí trong phòng.");
        }
        // Occupied is maintained by occupancy, never manually created or cleared here.
        if ((room.Status == RoomStatus.Occupied && request.Status != RoomStatus.Occupied)
            || (room.Status != RoomStatus.Occupied && request.Status == RoomStatus.Occupied)
            || (usage.CurrentResidents > 0 && request.Status != room.Status))
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_STATUS_MANAGED", "Trạng thái phòng có cư dân phải được cập nhật qua luồng nhận/trả phòng.", "status");
        }
        var code = request.RoomCode.Trim().ToUpperInvariant();
        await EnsureUniqueAsync(room.MiniHouseId, code, id, cancellationToken);
        room.UpdateDetails(code, request.Floor, request.Area, request.MonthlyPrice, request.Capacity,
            Clean(request.ElectricMeterCode), Clean(request.WaterMeterCode), Clean(request.Description), request.Status, clock.GetUtcNow().UtcDateTime);
        await SaveAsync(cancellationToken);
        return mapper.Map<RoomResponse>(room);
    }

    public async Task DeleteAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var room = await ManagedRoomAsync(id, actorId, isAdmin, cancellationToken);
        var usage = await roomRepository.GetUsageAsync(id, cancellationToken);
        if (usage.CurrentResidents > 0 || usage.HasActiveContract || room.Status == RoomStatus.Occupied)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_IN_USE", "Không thể xóa phòng còn cư dân hoặc hợp đồng đang hiệu lực.");
        }
        // Preserve foreign-key-linked history. Inactive rooms disappear from management lists.
        room.Deactivate(clock.GetUtcNow().UtcDateTime);
        await SaveAsync(cancellationToken);
    }

    private async Task<Room> ManagedRoomAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var room = await roomRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("room");
        await AuthorizeHouseAsync(room.MiniHouseId, actorId, isAdmin, cancellationToken);
        if (room.Status == RoomStatus.Inactive)
        {
            throw BusinessException.NotFound("room");
        }
        return room;
    }

    private async Task AuthorizeHouseAsync(Guid houseId, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty || !await roomRepository.CanManageHouseAsync(houseId, actorId, isAdmin, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Forbidden, "ROOM_ACCESS_DENIED", "Bạn không có quyền quản lý phòng của nhà này.");
        }
    }

    private async Task EnsureUniqueAsync(Guid houseId, string code, Guid? id, CancellationToken cancellationToken)
    {
        if (await roomRepository.CodeExistsAsync(houseId, code, id, cancellationToken))
        {
            throw DuplicateCode();
        }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw DuplicateCode();
        }
    }

    private static BusinessException DuplicateCode() =>
        new(ErrorKind.Conflict, "ROOM_CODE_EXISTS", "Mã phòng đã tồn tại trong nhà này (kể cả phòng đã ngừng sử dụng).", "roomCode");
    private static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "ROOM_VALIDATION", message, field);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void Validate(string code, int? floor, decimal? area, decimal price, int capacity,
        string? electricMeterCode, string? waterMeterCode, string? description)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 30)
            throw Invalid("roomCode", "Mã phòng bắt buộc và tối đa 30 ký tự.");
        if (floor is < 0)
            throw Invalid("floor", "Tầng phải từ 0 trở lên (0 là tầng trệt).");
        if (area is <= 0 or > 999999.99m || (area.HasValue && decimal.Round(area.Value, 2) != area.Value))
            throw Invalid("area", "Diện tích phải lớn hơn 0, tối đa 999999,99 m² và có tối đa 2 chữ số thập phân.");
        if (price is <= 0 or > 9999999999999999.99m || decimal.Round(price, 2) != price)
            throw Invalid("monthlyPrice", "Giá thuê phải lớn hơn 0, trong giới hạn lưu trữ và có tối đa 2 chữ số thập phân.");
        if (capacity is < 1 or > 20)
            throw Invalid("capacity", "Sức chứa phải từ 1 đến 20 người.");
        if (Clean(electricMeterCode)?.Length > 50)
            throw Invalid("electricMeterCode", "Mã công tơ điện tối đa 50 ký tự.");
        if (Clean(waterMeterCode)?.Length > 50)
            throw Invalid("waterMeterCode", "Mã công tơ nước tối đa 50 ký tự.");
        if (Clean(description)?.Length > 1000)
            throw Invalid("description", "Mô tả tối đa 1000 ký tự.");
    }
}
