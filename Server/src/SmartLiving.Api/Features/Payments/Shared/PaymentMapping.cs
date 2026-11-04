using System.Globalization;
using SmartLiving.Domain.Entities;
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
            Math.Max(0, outstanding - row.PendingAmount), row.DueDate, daysOverdue, row.Status, TransferNote(row), row.LastRemindedAt,
            RentDays(row, out var daysInPeriod), daysInPeriod);
    }

    /// <summary>Days of the due's period the contract covers (the whole month unless it starts or ends within it).</summary>
    private static int RentDays(MonthlyDueRow row, out int daysInPeriod)
    {
        if (!DateOnly.TryParseExact(row.PeriodMonth + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
        {
            daysInPeriod = 0;
            return 0;
        }
        var end = start.AddMonths(1).AddDays(-1);
        daysInPeriod = end.Day;
        var from = row.ContractStart > start ? row.ContractStart : start;
        var to = row.ContractEnd < end ? row.ContractEnd : end;
        return Math.Clamp(to.DayNumber - from.DayNumber + 1, 0, daysInPeriod);
    }

    public static PaymentResponse ToResponse(PaymentRow row) =>
        new(row.Id, row.MonthlyDueId, row.PeriodMonth, row.MiniHouseId, row.MiniHouseName, row.RoomCode, row.ResidentName,
            row.Amount, row.Method, row.ReferenceCode, row.EvidenceUrl is not null, row.RecordedBy != row.OwnerId,
            row.PaidAt, row.Status, row.ConfirmedAt, row.ConfirmedByName, row.RejectReason, ReceiptNo(row));

    public static PaymentAccountResponse ToResponse(PaymentAccountRow row) => ToResponse(row.MiniHouseId, row.MiniHouseName, row.Account);

    public static PaymentAccountResponse ToResponse(Guid miniHouseId, string miniHouseName, PaymentAccount? account) =>
        new(miniHouseId, miniHouseName, account is not null, account?.BankName, account?.AccountNumber, account?.AccountHolder,
            account?.Note, account?.UpdatedAt);

    /// <summary>Stable receipt number of a confirmed payment: confirmation date plus the start of the payment id.</summary>
    public static string? ReceiptNo(PaymentRow row) =>
        row.Status == PaymentStatus.Confirmed && row.ConfirmedAt is { } at
            ? string.Create(CultureInfo.InvariantCulture, $"PT-{at:yyyyMMdd}-{row.Id.ToString("N")[..8].ToUpperInvariant()}")
            : null;

    /// <summary>"Vietcombank – 0123456789 – NGUYEN VAN A" for notifications; empty when no account is set.</summary>
    public static string AccountText(PaymentAccount? account) =>
        account is null ? string.Empty : $"{account.BankName} – STK {account.AccountNumber} – {account.AccountHolder}";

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
