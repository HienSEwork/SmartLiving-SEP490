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
    IContractRepository contracts,
    IUnitOfWork unitOfWork)
{
    public async Task<(Room Room, MiniHouse House)> AuthorizeRoomAsync(
        Guid roomId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken,
        bool readOnly = false)
    {
        var room = await context.Set<Room>().FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
            ?? throw BusinessException.NotFound("Room");

        var house = await context.Set<MiniHouse>().FirstOrDefaultAsync(h => h.Id == room.MiniHouseId, cancellationToken)
            ?? throw BusinessException.NotFound("Mini-House");

        if (!isAdmin && house.OwnerId != actorId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "OCCUPANCY_ACCESS_DENIED", "Bạn không có quyền quản lý lưu trú tại toà nhà này.");
        }

        // The history of a closed room stays readable.
        if (room.Status == RoomStatus.Inactive && !readOnly)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_INACTIVE", "Phòng đã ngưng hoạt động, không thể thực hiện thủ tục lưu trú.");
        }

        return (room, house);
    }

    public async Task<Occupancy> GetManagedOccupancyAsync(
        Guid occupancyId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken,
        bool readOnly = false)
    {
        var occupancy = await occupancyRepository.GetByIdAsync(occupancyId, cancellationToken)
            ?? throw BusinessException.NotFound("Occupancy");

        await AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken, readOnly);
        return occupancy;
    }

    public async Task EnsureCapacityAsync(
        Room room,
        Guid? excludeOccupancyId,
        CancellationToken cancellationToken)
    {
        var activeCount = await occupancyRepository.CountActiveByRoomAsync(room.Id, excludeOccupancyId, cancellationToken);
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

    /// <summary>
    /// BR-23 for someone arriving: an occupied room has one representative and it is a person who lives there. The
    /// newcomer takes the role when nobody else can hold it: the room has no representative, or the one it has is still
    /// waiting to move in (returned as <c>Replaces</c>). Otherwise asking for the role is refused.
    /// </summary>
    public async Task<(bool Represents, Occupancy? Replaces)> DecideRepresentativeAsync(
        Room room,
        bool movesInNow,
        bool requested,
        Guid? excludeOccupancyId,
        CancellationToken cancellationToken)
    {
        var current = await context.Set<Occupancy>()
            .Where(o => o.RoomId == room.Id && o.Id != excludeOccupancyId
                && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active))
            .ToListAsync(cancellationToken);
        var representative = current.Find(o => o.IsRepresentative);
        if (movesInNow && representative is null or { Status: OccupancyStatus.Assigned })
        {
            return (true, representative);
        }
        if (representative is not null)
        {
            return requested ? throw OccupancyValidation.RepresentativeAlreadyExists(room.RoomCode) : (false, null);
        }
        if (current.Exists(o => o.Status == OccupancyStatus.Active))
        {
            return requested ? throw OccupancyValidation.RepresentativeMustLiveThere(room.RoomCode, "isRepresentative") : (false, null);
        }
        return (true, null);
    }

    /// <summary>
    /// BR-23: who represents the room after <paramref name="leaving"/>: the roommate the owner chose, else the next one
    /// (see <see cref="IOccupancyRepository.FindNextRepresentativeAsync"/>). Null when it was not the representative or
    /// nobody is left.
    /// </summary>
    public async Task<Occupancy?> ChooseSuccessorAsync(Occupancy leaving, Guid? chosenId, CancellationToken cancellationToken)
    {
        if (!leaving.IsRepresentative)
        {
            return null;
        }
        var next = await occupancyRepository.FindNextRepresentativeAsync(leaving.RoomId, leaving.Id, cancellationToken);
        if (chosenId is null || chosenId == next?.Id)
        {
            return next;
        }
        var chosen = await context.Set<Occupancy>().FirstOrDefaultAsync(o => o.Id == chosenId && o.Id != leaving.Id
            && o.RoomId == leaving.RoomId && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active), cancellationToken);
        if (chosen is null || (next?.Status == OccupancyStatus.Active && chosen.Status != OccupancyStatus.Active))
        {
            throw new BusinessException(ErrorKind.Validation, "INVALID_REPRESENTATIVE",
                "Người đại diện mới phải là người đang ở phòng này.", "nextRepresentativeOccupancyId");
        }
        return chosen;
    }

    /// <summary>
    /// BR-20: the room has a contract in force that day, and its holder did not leave the room. A holder who signed but
    /// has not arrived yet does not keep roommates out.
    /// </summary>
    public async Task EnsureContractCoversAsync(Room room, Guid arrivingResidentId, DateOnly day, CancellationToken cancellationToken)
    {
        var contract = await contracts.FindCoveringAsync(room.Id, day, cancellationToken)
            ?? throw OccupancyValidation.ContractNotInForce(room.RoomCode, day);
        if (contract.ResidentId == arrivingResidentId)
        {
            return;
        }
        var holderStays = await context.Set<Occupancy>()
            .Where(o => o.RoomId == room.Id && o.ResidentId == contract.ResidentId)
            .Select(o => o.Status)
            .ToListAsync(cancellationToken);
        var holderIsHere = holderStays.Exists(s => s is OccupancyStatus.Assigned or OccupancyStatus.Active);
        var stillRents = await context.Set<Resident>().AnyAsync(r => r.Id == contract.ResidentId && r.Status == ActiveStatus.Active, cancellationToken);
        if (!holderIsHere && (holderStays.Count > 0 || !stillRents))
        {
            throw OccupancyValidation.ContractHolderLeft(room.RoomCode, contract.ContractNo);
        }
    }

    /// <summary>Stays of one person never overlap: they move in on or after the day they left their last room.</summary>
    public async Task EnsureAfterLastStayAsync(Guid residentId, DateOnly date, CancellationToken cancellationToken)
    {
        var leftOn = await context.Set<Occupancy>().Where(o => o.ResidentId == residentId).MaxAsync(o => o.CheckOutDate, cancellationToken);
        if (leftOn is { } left && date < left)
        {
            throw new BusinessException(ErrorKind.Validation, "INVALID_OCCUPANCY_DATES",
                $"Cư dân trả phòng lần trước ngày {left:dd/MM/yyyy}. Ngày vào ở không được trước ngày này.", "checkInDate");
        }
    }

    /// <summary>BR-17: the waiting room is given up only after the contract signed for it is ended.</summary>
    public async Task EnsureNoOpenContractAsync(Guid residentId, CancellationToken cancellationToken)
    {
        if (await context.Set<RentalContract>().AnyAsync(c => c.ResidentId == residentId
                && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Draft), cancellationToken))
        {
            throw OccupancyValidation.HoldsContract();
        }
    }

    /// <summary>The room is Vacant once nobody lives in it; people still waiting to move in do not occupy it.</summary>
    public async Task FreeRoomIfEmptyAsync(Room room, Guid leavingOccupancyId, DateTime now, CancellationToken cancellationToken)
    {
        if (room.Status == RoomStatus.Occupied
            && !await context.Set<Occupancy>().AnyAsync(o => o.RoomId == room.Id && o.Id != leavingOccupancyId
                && o.Status == OccupancyStatus.Active, cancellationToken))
        {
            room.SetStatus(RoomStatus.Vacant, now);
        }
    }

    /// <summary>
    /// Saves a stay that just left its room (checked out, transferred or cancelled), then makes
    /// <paramref name="successor"/> the room's representative. <paramref name="claim"/> runs after the departure is
    /// saved, in the same transaction (the transfer's new stay).
    /// </summary>
    public Task SaveDepartureAsync(Occupancy? successor, DateTime now, CancellationToken cancellationToken, Func<Task>? claim = null) =>
        successor is null && claim is null
            ? SaveAsync(cancellationToken)
            : SaveInOrderAsync(async () =>
            {
                successor?.SetRepresentative(true, now);
                if (claim is not null)
                {
                    await claim();
                }
            }, cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        MapConflictsAsync(() => unitOfWork.SaveChangesAsync(cancellationToken));

    /// <summary>
    /// Saves the pending "release" changes (old representative cleared, old stay closed) before applying and saving
    /// <paramref name="claim"/>, in one transaction. EF does not order updates by filtered unique indexes, so saving
    /// both at once could hit UX_Occupancies_Representative or UX_Occupancies_CurrentResident.
    /// </summary>
    public Task SaveInOrderAsync(Func<Task> claim, CancellationToken cancellationToken) =>
        MapConflictsAsync(() => unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await unitOfWork.SaveChangesAsync(ct);
            await claim();
            await unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken));

    private static async Task MapConflictsAsync(Func<Task> save)
    {
        try
        {
            await save();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONCURRENCY_CONFLICT",
                "Lượt lưu trú vừa được thay đổi ở nơi khác. Vui lòng tải lại và thử lại.");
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
