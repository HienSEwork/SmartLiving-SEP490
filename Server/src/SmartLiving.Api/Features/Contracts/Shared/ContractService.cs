using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>Status changes of a contract, written to the audit log as its history (BR-47, BR-44).</summary>
public static class ContractAuditAction
{
    public const string Created = "CONTRACT_CREATED";
    public const string Activated = "CONTRACT_ACTIVATED";
    public const string Renewed = "CONTRACT_RENEWED";
    public const string Terminated = "CONTRACT_TERMINATED";
    public const string Expired = "CONTRACT_EXPIRED";
    public const string ExpiryReminded = "CONTRACT_EXPIRY_REMINDED";
    public const string HolderChanged = "CONTRACT_HOLDER_CHANGED";

    public static readonly IReadOnlyList<string> All = [Created, Activated, Renewed, Terminated, Expired, ExpiryReminded, HolderChanged];
}

/// <summary>A contract loaded inside the owner's scope, with the records shown alongside it.</summary>
public sealed record ManagedContract(RentalContract Contract, Room Room, MiniHouse House, Resident Resident);

/// <summary>What a holder still owes: dues not fully paid, and repair costs they bear that are not on a due yet (BR-37).</summary>
public sealed record ContractOwing(int Count, decimal Amount, decimal Repairs);

/// <summary>
/// Shared by the FE-22 use cases: owner data scope (BR-05), validation, contract numbers, history entries and resident
/// notifications. Every change is saved with its history entry in one unit of work.
/// </summary>
public sealed class ContractService(
    SmartLivingDbContext context,
    IContractRepository contracts,
    IMaintenanceChargeRepository repairCharges,
    IAuditLogRepository auditLogs,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock)
{
    public const string EntityName = "RentalContract";
    public const int MaxReasonLength = 300;
    public const int MaxTermsLength = 4000;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public DateOnly Today => VietnamTime.DateOf(Now);

    public async Task<ManagedContract> GetManagedAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var contract = await contracts.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("contract");
        var (room, house) = await GetManagedRoomAsync(contract.RoomId, ownerId, cancellationToken);
        var resident = await context.Set<Resident>().FirstAsync(r => r.Id == contract.ResidentId, cancellationToken);
        return new ManagedContract(contract, room, house, resident);
    }

    /// <summary>BR-05: the room must be in a Mini-House of the owner.</summary>
    public async Task<(Room Room, MiniHouse House)> GetManagedRoomAsync(Guid roomId, Guid ownerId, CancellationToken cancellationToken)
    {
        var room = await context.Set<Room>().FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken)
            ?? throw BusinessException.NotFound("Room");
        var house = await context.Set<MiniHouse>().FirstAsync(h => h.Id == room.MiniHouseId, cancellationToken);
        if (house.OwnerId != ownerId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "CONTRACT_ACCESS_DENIED", "Bạn không có quyền quản lý hợp đồng của phòng này.");
        }
        return (room, house);
    }

    /// <summary>BR-19: the resident belongs to the same owner.</summary>
    public async Task<Resident> GetManagedResidentAsync(Guid residentId, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == residentId, cancellationToken)
            ?? throw BusinessException.NotFound("Resident");
        if (resident.OwnerId != ownerId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "CONTRACT_ACCESS_DENIED", "Cư dân này không thuộc nhà trọ của bạn.", "residentId");
        }
        return resident;
    }

    /// <summary>
    /// BR-19: a room that has people is contracted to one of them. An empty room can be contracted to any resident of
    /// the owner: that is how someone moves in or transfers, because BR-20 needs the contract first.
    /// </summary>
    public async Task EnsureHolderFitsRoomAsync(Room room, Guid residentId, CancellationToken cancellationToken)
    {
        var occupants = await context.Set<Occupancy>()
            .Where(o => o.RoomId == room.Id && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active))
            .Select(o => o.ResidentId)
            .ToListAsync(cancellationToken);
        if (occupants.Count > 0 && !occupants.Contains(residentId))
        {
            throw new BusinessException(ErrorKind.Conflict, "HOLDER_NOT_IN_ROOM",
                $"Phòng {room.RoomCode} đang có người ở. Người đứng tên hợp đồng phải là một trong những người ở phòng này.",
                "residentId");
        }
    }

    /// <summary>A contract cannot start or continue for someone who no longer rents here.</summary>
    public static void EnsureHolderStillRents(Resident resident)
    {
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_INACTIVE",
                "Người đứng tên đã ngưng thuê. Hãy đổi người đứng tên hoặc lập hợp đồng mới cho người đang ở.", "residentId");
        }
    }

    /// <summary>A contract is made, activated or renewed only for a room in use, in a house in use.</summary>
    public static void EnsureRentable(Room room, MiniHouse house)
    {
        house.EnsureActive();
        if (room.Status == RoomStatus.Inactive)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_INACTIVE", "Phòng đã ngưng hoạt động, không thể lập hợp đồng.", "roomId");
        }
    }

    public static void ValidateTerms(DateOnly start, DateOnly end, decimal rent, decimal deposit, int dueDay, string? terms)
    {
        if (end <= start) throw Invalid("endDate", "Ngày kết thúc phải sau ngày bắt đầu.");
        if (rent <= 0) throw Invalid("monthlyRent", "Tiền thuê hằng tháng phải lớn hơn 0.");
        if (deposit < 0) throw Invalid("depositAmount", "Tiền cọc không được âm.");
        if (dueDay is < 1 or > 28) throw Invalid("paymentDueDay", "Ngày đóng tiền phải từ 1 đến 28.");
        if (terms?.Trim().Length > MaxTermsLength) throw Invalid("terms", $"Điều khoản tối đa {MaxTermsLength} ký tự.");
    }

    /// <summary>BR-47, BR-48: no Active contract on the same days, and no day already charged under an ended one.</summary>
    public async Task EnsureNoOverlapAsync(Guid roomId, DateOnly start, DateOnly end, Guid? excludeId, CancellationToken cancellationToken)
    {
        if (await contracts.HasOverlappingActiveAsync(roomId, start, end, excludeId, cancellationToken))
        {
            throw Overlap();
        }
        if (await contracts.FindChargedInAsync(roomId, start, end, cancellationToken) is { } ended)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_OVERLAP",
                $"Hợp đồng {ended.ContractNo} của phòng này đã tính tiền thuê đến ngày {ended.LastDay:dd/MM/yyyy}. Hợp đồng mới phải bắt đầu từ ngày đó trở đi.",
                "startDate");
        }
    }

    public async Task<string> NextContractNoAsync(CancellationToken cancellationToken) =>
        (await NextContractNosAsync(1, cancellationToken))[0];

    public async Task<IReadOnlyList<string>> NextContractNosAsync(int count, CancellationToken cancellationToken)
    {
        var year = Today.Year;
        var last = await contracts.MaxSequenceForYearAsync(year, cancellationToken);
        return Enumerable.Range(last + 1, count).Select(n => $"HD-{year}-{n:D4}").ToList();
    }

    /// <summary>
    /// Contracts whose holder left the room (or no longer rents here): the contract has to be moved to someone
    /// who stays, or ended. A holder who signed but has not arrived yet is not counted.
    /// </summary>
    public async Task<HashSet<Guid>> HolderLeftAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken)
    {
        var holders = await (
                from contract in context.Set<RentalContract>().AsNoTracking()
                join resident in context.Set<Resident>().AsNoTracking() on contract.ResidentId equals resident.Id
                where contractIds.Contains(contract.Id)
                select new { contract.Id, contract.RoomId, contract.ResidentId, StillRents = resident.Status == ActiveStatus.Active })
            .ToListAsync(cancellationToken);
        var residentIds = holders.Select(h => h.ResidentId).ToList();
        var stays = (await context.Set<Occupancy>().AsNoTracking()
                .Where(o => residentIds.Contains(o.ResidentId))
                .Select(o => new { o.RoomId, o.ResidentId, o.Status })
                .ToListAsync(cancellationToken))
            .ToLookup(o => (o.RoomId, o.ResidentId), o => o.Status);
        return holders
            .Where(h =>
            {
                var here = stays[(h.RoomId, h.ResidentId)].ToList();
                return !here.Exists(s => s is OccupancyStatus.Active or OccupancyStatus.Assigned) && (here.Count > 0 || !h.StillRents);
            })
            .Select(h => h.Id)
            .ToHashSet();
    }

    /// <summary>What is still owed under these contracts. Summed in memory: SQLite (tests) cannot SUM decimals.</summary>
    public async Task<ContractOwing> OwingAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken)
    {
        var rows = await context.Set<MonthlyDue>().AsNoTracking()
            .Where(d => contractIds.Contains(d.ContractId) && (d.Status == MonthlyDueStatus.Unpaid
                || d.Status == MonthlyDueStatus.PartiallyPaid || d.Status == MonthlyDueStatus.Overdue))
            .Select(d => d.TotalAmount - d.PaidAmount)
            .ToListAsync(cancellationToken);
        var repairs = await repairCharges.PendingTotalsAsync(contractIds, cancellationToken);
        return new ContractOwing(rows.Count, rows.Sum(), repairs.Values.Sum());
    }

    public async Task RecordAsync(string action, RentalContract contract, Guid actorId, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var traceId = http?.TraceIdentifier;
        await auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), actorId, action, EntityName, contract.Id.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(), traceId is { Length: > 64 } ? traceId[..64] : traceId, Now), cancellationToken);
    }

    /// <summary>Queued with the unit of work; a resident without an app account is simply not notified.</summary>
    public async Task NotifyResidentAsync(Resident resident, RentalContract contract, string title, string content, CancellationToken cancellationToken)
    {
        if (resident.UserId is { } userId)
        {
            await notifications.EnqueueSystemAsync(userId, title, content, EntityName, contract.Id, cancellationToken);
        }
    }

    public Task SaveAsync(CancellationToken cancellationToken) => MapConflictsAsync(() => unitOfWork.SaveChangesAsync(cancellationToken));

    /// <summary>Saves the released contract before the claim runs, in one transaction (UX_Contracts_ActiveRoom).</summary>
    public Task SaveInOrderAsync(Func<Task> claim, CancellationToken cancellationToken) =>
        MapConflictsAsync(() => unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await unitOfWork.SaveChangesAsync(ct);
            await claim();
            await unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken));

    public static ContractResponse ToResponse(ManagedContract m) => ToResponse(m.Contract, m.Room, m.House, m.Resident);

    public static ContractResponse ToResponse(RentalContract c, Room? room, MiniHouse? house, Resident? resident) => new(
        c.Id, c.ContractNo, c.MiniHouseId, house?.Name, c.RoomId, room?.RoomCode, c.ResidentId, resident?.FullName,
        resident?.Phone, c.StartDate, c.EndDate, c.MonthlyRent, c.DepositAmount, c.PaymentDueDay, c.Terms, c.Status,
        c.RenewedFromId, c.TerminationReason, c.TerminatedAt, c.CreatedAt, c.UpdatedAt);

    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "MSG03", message, field);

    private static BusinessException Overlap() =>
        new(ErrorKind.Conflict, "CONTRACT_OVERLAP", "Phòng đã có hợp đồng đang hiệu lực trong khoảng thời gian này.");

    private static BusinessException ChangedMeanwhile() =>
        new(ErrorKind.Conflict, "CONCURRENCY_CONFLICT", "Hợp đồng vừa được thay đổi ở nơi khác. Vui lòng tải lại và thử lại.");

    private static async Task MapConflictsAsync(Func<Task> save)
    {
        try
        {
            await save();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw ChangedMeanwhile();
        }
        // Two contracts made at the same moment got the same number: nothing is wrong with the period.
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 } sql
            && sql.Message.Contains("IX_Contracts_ContractNo", StringComparison.OrdinalIgnoreCase))
        {
            throw ChangedMeanwhile();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw Overlap();
        }
    }
}
