using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-23 data access for <see cref="MonthlyDue"/>.</summary>
public interface IMonthlyDueRepository : IGenericRepository<MonthlyDue>
{
    /// <summary>Dues visible in <paramref name="scope"/>, newest period first (not tracked).</summary>
    Task<IReadOnlyList<MonthlyDueRow>> ListRowsAsync(PaymentScope scope, MonthlyDueFilter filter, CancellationToken cancellationToken);

    /// <summary>One due with its contract, room, Mini-House and resident, when it is visible in <paramref name="scope"/>.</summary>
    Task<MonthlyDueRow?> GetRowAsync(PaymentScope scope, Guid id, CancellationToken cancellationToken);

    /// <summary>Unpaid, partially paid or overdue dues in <paramref name="scope"/> (tracked), for the daily monitor.</summary>
    Task<IReadOnlyList<MonthlyDue>> ListOpenAsync(PaymentScope scope, CancellationToken cancellationToken);

    /// <summary>
    /// Active contracts of <paramref name="ownerId"/> (optionally one Mini-House) that cover <paramref name="period"/>,
    /// with the issued utility invoice of their room for that period and whether a due already exists.
    /// </summary>
    Task<IReadOnlyList<DueCandidateRow>> ListCandidatesAsync(Guid ownerId, Guid? miniHouseId, string period,
        DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken);

    /// <summary>
    /// Lines of the utility bill a due charges (FE-23 + FE-07/08), each with the meter reading behind it, by period
    /// then utility. Empty when the due has no bill.
    /// </summary>
    Task<IReadOnlyList<DueUtilityLineRow>> ListUtilityLinesAsync(Guid dueId, CancellationToken cancellationToken);

    /// <summary>The bill of a due (tracked), to mark it paid with the due.</summary>
    Task<Invoice?> FindInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken);

    /// <summary>True when <paramref name="miniHouseId"/> is an active Mini-House of <paramref name="ownerId"/> (BR-10).</summary>
    Task<bool> IsActiveMiniHouseOfOwnerAsync(Guid ownerId, Guid miniHouseId, CancellationToken cancellationToken);

    /// <summary>Owners with at least one unpaid, partly paid or overdue due, for the daily due monitor (UC-109).</summary>
    Task<IReadOnlyList<Guid>> ListOwnersWithOpenDuesAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Whose data a caller may see (BR-05): an owner sees the dues of their Mini-Houses, a resident the dues of the
/// contracts they are party to. Exactly one of the two is set.
/// </summary>
public sealed record PaymentScope(Guid? OwnerId, Guid? ResidentUserId);

/// <summary>Optional filters of the due list (UC-107).</summary>
public sealed record MonthlyDueFilter(string? PeriodMonth, string? Status, Guid? MiniHouseId);

/// <summary>A monthly due with the names needed to show it and the amount reported by the resident but not yet confirmed.</summary>
public sealed record MonthlyDueRow(
    Guid Id, Guid ContractId, string ContractNo, Guid MiniHouseId, string MiniHouseName, Guid OwnerId, Guid RoomId,
    string RoomCode, Guid ResidentId, string ResidentName, Guid? ResidentUserId, string PeriodMonth, decimal RentAmount,
    decimal UtilityAmount, decimal OtherAmount, decimal TotalAmount,
    decimal PaidAmount, decimal PendingAmount, DateOnly DueDate, string Status, DateTime? LastRemindedAt, DateTime UpdatedAt,
    DateOnly ContractStart, DateOnly ContractEnd);

/// <summary>
/// An active contract that could get a due for a period (UC-107 generation), with its due of that period when one
/// exists (<see cref="DueId"/>) and the room's utility bill of that period issued by FE-09 that no due charges yet (<see cref="InvoiceId"/>).
/// </summary>
public sealed record DueCandidateRow(
    Guid ContractId, string ContractNo, Guid MiniHouseId, string MiniHouseName, Guid RoomId, string RoomCode, string ResidentName,
    Guid? ResidentUserId, decimal MonthlyRent, int PaymentDueDay, DateOnly ContractStart, DateOnly ContractEnd, Guid? DueId,
    string? DueStatus, bool DueHasBill, Guid? InvoiceId, string? InvoiceNo, decimal? InvoiceTotal)
{
    public bool HasDue => DueId is not null;
}

/// <summary>One line of a utility bill and the meter reading it charges (reading fields are null for other lines).</summary>
public sealed record DueUtilityLineRow(
    string ItemType, string Description, decimal Quantity, decimal UnitPrice, decimal Amount, string? PeriodMonth,
    decimal? PreviousIndex, decimal? CurrentIndex);
