using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>Authorization and business rule enforcement for room occupancies (FE-06).</summary>
public sealed class OccupancyAccessService(
    SmartLivingDbContext context,
    IOccupancyRepository occupancyRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<(Room Room, MiniHouse House)> AuthorizeRoomAsync(
        Guid roomId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var room = await context.Set<Room>().FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
            ?? throw BusinessException.NotFound("Room");

        var house = await context.Set<MiniHouse>().FirstOrDefaultAsync(h => h.Id == room.MiniHouseId, cancellationToken)
            ?? throw BusinessException.NotFound("Mini-House");

        if (!isAdmin && house.OwnerId != actorId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "OCCUPANCY_ACCESS_DENIED", "Bạn không có quyền quản lý lưu trú tại toà nhà này.");
        }

        if (room.Status == RoomStatus.Inactive)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_INACTIVE", "Phòng đã ngưng hoạt động, không thể thực hiện thủ tục lưu trú.");
        }

        return (room, house);
    }

    public async Task<Occupancy> GetManagedOccupancyAsync(
        Guid occupancyId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await occupancyRepository.GetByIdAsync(occupancyId, cancellationToken)
            ?? throw BusinessException.NotFound("Occupancy");

        await AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken);
        return occupancy;
    }

    public async Task EnsureCapacityAsync(
        Room room,
        Guid? excludeOccupancyId,
        CancellationToken cancellationToken)
    {
        var activeCount = await occupancyRepository.CountActiveByRoomAsync(room.Id, cancellationToken);
        if (activeCount >= room.Capacity)
        {
            throw OccupancyValidation.RoomCapacityExceeded(room.Capacity);
        }
    }

    public async Task EnsureNoActiveResidentAsync(
        Guid residentId,
        string residentName,
        Guid? excludeOccupancyId,
        CancellationToken cancellationToken)
    {
        if (await occupancyRepository.HasActiveResidentAsync(residentId, excludeOccupancyId, cancellationToken))
        {
            throw OccupancyValidation.ResidentAlreadyActive(residentName);
        }
    }

    public async Task EnsureSingleRepresentativeAsync(
        Guid roomId,
        string roomCode,
        bool isRepresentative,
        Guid? excludeOccupancyId,
        CancellationToken cancellationToken)
    {
        if (isRepresentative && await occupancyRepository.HasActiveRepresentativeAsync(roomId, excludeOccupancyId, cancellationToken))
        {
            throw OccupancyValidation.RepresentativeAlreadyExists(roomCode);
        }
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "OCCUPANCY_CONFLICT",
                "Xung đột dữ liệu lưu trú: Cư dân đã có phòng lưu trú hoặc phòng đã có người đại diện.");
        }
    }
}
