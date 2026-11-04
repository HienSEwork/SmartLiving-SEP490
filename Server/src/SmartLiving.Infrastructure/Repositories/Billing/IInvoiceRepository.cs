using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-09 data access for <see cref="Invoice"/>.</summary>
public interface IInvoiceRepository : IGenericRepository<Invoice>
{
    /// <summary>Bills visible in <paramref name="scope"/>, newest period first (not tracked).</summary>
    Task<IReadOnlyList<InvoiceRow>> ListRowsAsync(BillingScope scope, InvoiceFilter filter, CancellationToken cancellationToken);

    /// <summary>One bill with its room and resident, when it is visible in <paramref name="scope"/>.</summary>
    Task<InvoiceRow?> GetRowAsync(BillingScope scope, Guid id, CancellationToken cancellationToken);

    /// <summary>Lines of the bills with the meter reading behind each one, in bill order.</summary>
    Task<IReadOnlyList<InvoiceLineRow>> ListLinesAsync(IReadOnlyCollection<Guid> invoiceIds, CancellationToken cancellationToken);

    /// <summary>
    /// Meter readings of the rooms not billed yet, up to and including <paramref name="toPeriod"/> (tracked, so issuing
    /// a bill can lock them, BR-27).
    /// </summary>
    Task<List<MeterReading>> ListUnbilledReadingsAsync(IReadOnlyCollection<Guid> roomIds, string toPeriod, CancellationToken cancellationToken);

    /// <summary>
    /// Unlocks the readings of a cancelled bill (BR-27) so they can be corrected and billed again; added to the unit of
    /// work, the caller saves.
    /// </summary>
    Task UnlockReadingsAsync(IReadOnlyCollection<Guid> readingIds, CancellationToken cancellationToken);

    /// <summary>Accounts of the residents living in the room now (assigned or checked in), to tell them about a bill.</summary>
    Task<IReadOnlyList<Guid>> ListOccupantUserIdsAsync(Guid roomId, CancellationToken cancellationToken);

    /// <summary>The period of the monthly due charging the bill, or null when no due charges it (FE-23).</summary>
    Task<string?> ChargingDuePeriodAsync(Guid invoiceId, CancellationToken cancellationToken);

    /// <summary>
    /// Rooms of the owner's active Mini-Houses (optionally one house or one room) with what billing a period needs:
    /// who receives the bill, who lives there, the bill already issued and the room transfers of the period (UC-42).
    /// </summary>
    Task<IReadOnlyList<BillingRoomRow>> ListBillingRoomsAsync(Guid ownerId, Guid? miniHouseId, Guid? roomId, string period,
        DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken);
}

/// <summary>An owner sees the bills of their Mini-Houses, a resident the bills of the rooms they live or lived in.</summary>
public sealed record BillingScope(Guid? OwnerId, Guid? ResidentUserId);

/// <summary>Optional filters of the bill list (UC-44).</summary>
public sealed record InvoiceFilter(string? PeriodMonth, Guid? RoomId, Guid? MiniHouseId, string? Status);

/// <summary>A bill with the names needed to show it.</summary>
public sealed record InvoiceRow(
    Guid Id, string InvoiceNo, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, Guid OwnerId,
    string? ResidentName, string PeriodMonth, decimal TotalAmount, DateOnly DueDate, string Status, DateTime? IssuedAt, DateTime CreatedAt);

/// <summary>One line of a bill and the meter reading it charges (reading fields are null for other lines).</summary>
public sealed record InvoiceLineRow(
    Guid InvoiceId, string ItemType, string Description, decimal Quantity, decimal UnitPrice, decimal Amount,
    Guid? RoomId, string? PeriodMonth, decimal? PreviousIndex, decimal? CurrentIndex);

/// <summary>
/// A room to bill for a period. <see cref="RecipientOccupancyId"/> is the room representative (or the person living
/// there) the bill is addressed to, null when nobody lived in the room during the period.
/// <see cref="TransfersIn"/> are rooms a resident of this room left during the period by a transfer: their move-out
/// readings are charged on this room's bill (UC-42). <see cref="TransferredOut"/> is true when someone left this room by
/// a transfer during the period, so its move-out readings belong to the new room's bill.
/// </summary>
public sealed record BillingRoomRow(
    Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, string? ElectricMeterCode, string? WaterMeterCode,
    Guid? RecipientOccupancyId, string? RecipientName, IReadOnlyList<Guid> OccupantUserIds, int? PaymentDueDay,
    Guid? InvoiceId, string? InvoiceNo, IReadOnlyList<TransferSource> TransfersIn, bool TransferredOut);

/// <summary>The room a resident moved out of, by a transfer, during the billed period.</summary>
public sealed record TransferSource(Guid RoomId, string RoomCode, Guid MiniHouseId, string ResidentName);
