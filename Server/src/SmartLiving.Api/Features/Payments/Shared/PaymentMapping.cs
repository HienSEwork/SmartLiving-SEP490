using System.Globalization;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

/// <summary>Builds the FE-23 responses; some fields depend on the current date (days overdue).</summary>
public static class PaymentMapping
{
    public static DueResponse ToResponse(MonthlyDueRow row, DateOnly today)
    {
        var outstanding = Math.Max(0, row.TotalAmount - row.PaidAmount);
        var daysOverdue = outstanding > 0 && today > row.DueDate ? today.DayNumber - row.DueDate.DayNumber : 0;
        return new DueResponse(row.Id, row.PeriodMonth, row.ContractNo, row.MiniHouseId, row.MiniHouseName, row.RoomId,
            row.RoomCode, row.ResidentName, row.RentAmount, row.UtilityAmount, row.OtherAmount,
            row.TotalAmount, row.PaidAmount, row.PendingAmount, outstanding,
            Math.Max(0, outstanding - row.PendingAmount), row.DueDate, daysOverdue, row.Status, TransferNote(row));
    }

    public static PaymentResponse ToResponse(PaymentRow row) =>
        new(row.Id, row.MonthlyDueId, row.PeriodMonth, row.MiniHouseId, row.MiniHouseName, row.RoomCode, row.ResidentName,
            row.Amount, row.Method, row.ReferenceCode, row.EvidenceUrl is not null, row.RecordedBy != row.OwnerId,
            row.PaidAt, row.Status, row.ConfirmedAt, row.RejectReason);

    /// <summary>
    /// Standard bank-transfer description so the owner can match a transfer to its due, e.g. "SL A101 T10-2026".
    /// Letters and digits only: banks strip accents and most symbols.
    /// </summary>
    public static string TransferNote(MonthlyDueRow row)
    {
        var parts = row.PeriodMonth.Split('-');
        var period = parts.Length == 2 ? $"T{parts[1]}-{parts[0]}" : row.PeriodMonth;
        var room = new string(row.RoomCode.Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpper(CultureInfo.InvariantCulture);
        return $"SL {room} {period}";
    }
}
