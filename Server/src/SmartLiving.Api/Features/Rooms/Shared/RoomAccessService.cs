using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>Data scope (only rooms of houses the caller manages) and saving with the unique room-code rule.</summary>
public sealed class RoomAccessService(IRoomRepository roomRepository, IUnitOfWork unitOfWork)
{
    /// <summary>An active room of a house the caller manages; otherwise NOT_FOUND or ROOM_ACCESS_DENIED.</summary>
    public async Task<Room> GetManagedRoomAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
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

    public async Task AuthorizeHouseAsync(Guid houseId, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty || !await roomRepository.CanManageHouseAsync(houseId, actorId, isAdmin, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Forbidden, "ROOM_ACCESS_DENIED", "Bạn không có quyền quản lý phòng của nhà này.");
        }
    }

    public async Task EnsureUniqueCodeAsync(Guid houseId, string code, Guid? id, CancellationToken cancellationToken)
    {
        if (await roomRepository.CodeExistsAsync(houseId, code, id, cancellationToken))
        {
            throw RoomValidation.DuplicateCode();
        }
    }

    /// <summary>Commits; a unique-index race on the room code becomes ROOM_CODE_EXISTS.</summary>
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw RoomValidation.DuplicateCode();
        }
    }
}
