using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-23 data access for <see cref="Payment"/>.</summary>
public interface IPaymentRepository : IGenericRepository<Payment>
{
    /// <summary>Payments visible in <paramref name="scope"/>, newest first (not tracked).</summary>
    Task<IReadOnlyList<PaymentRow>> ListRowsAsync(PaymentScope scope, PaymentFilter filter, CancellationToken cancellationToken);

    /// <summary>One payment when it is visible in <paramref name="scope"/>.</summary>
    Task<PaymentRow?> GetRowAsync(PaymentScope scope, Guid id, CancellationToken cancellationToken);
}

/// <summary>Optional filters of the payment history (UC-110).</summary>
public sealed record PaymentFilter(Guid? MonthlyDueId, string? PeriodMonth, string? Status, Guid? MiniHouseId);

/// <summary>A payment with the due, room, Mini-House and resident it belongs to.</summary>
public sealed record PaymentRow(
    Guid Id, Guid MonthlyDueId, string PeriodMonth, Guid MiniHouseId, string MiniHouseName, Guid OwnerId, string RoomCode,
    string ResidentName, decimal Amount, string Method, string? ReferenceCode, string? EvidenceUrl, DateTime PaidAt,
    string Status, Guid RecordedBy, DateTime? ConfirmedAt, string? ConfirmedByName, string? RejectReason, DateTime CreatedAt);
