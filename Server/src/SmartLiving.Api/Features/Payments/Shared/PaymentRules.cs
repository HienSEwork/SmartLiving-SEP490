using System.Globalization;
using System.Text.RegularExpressions;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 input rules (BR-48) shared by the payment use cases.</summary>
public static partial class PaymentRules
{
    /// <summary>VND has no minor unit; one payment is capped to catch typing mistakes.</summary>
    public const decimal MaxPaymentAmount = 1_000_000_000m;
    public const int MinReferenceLength = 3;
    public const int MaxReferenceLength = 100;
    public const int MinRejectReasonLength = 5;
    public const int MaxRejectReasonLength = 300;
    /// <summary>A payment can be back-dated at most this far (late data entry).</summary>
    public const int MaxBackdateDays = 365;
    /// <summary>The resident is reminded this many days before the due date.</summary>
    public const int ReminderDays = 3;

    public static readonly string[] DueStatuses =
    [
        MonthlyDueStatus.Unpaid, MonthlyDueStatus.PartiallyPaid, MonthlyDueStatus.Paid, MonthlyDueStatus.Overdue, MonthlyDueStatus.Cancelled,
    ];

    public static readonly string[] PaymentStatuses = [PaymentStatus.Pending, PaymentStatus.Confirmed, PaymentStatus.Rejected];

    public static readonly string[] Methods = [PaymentMethod.Cash, PaymentMethod.BankTransfer];

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Optional <c>yyyy-MM</c> billing period.</summary>
    public static string? Period(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var period = value.Trim();
        return PeriodPattern().IsMatch(period) ? period : throw Invalid("period", "The period must use the format yyyy-MM.");
    }

    /// <summary>Optional status, matched case-insensitively against <paramref name="allowed"/>.</summary>
    public static string? Status(string? value, string[] allowed) =>
        string.IsNullOrWhiteSpace(value) ? null
        : allowed.FirstOrDefault(s => string.Equals(s, value.Trim(), StringComparison.OrdinalIgnoreCase))
          ?? throw Invalid("status", $"Status must be one of: {string.Join(", ", allowed)}.");

    /// <summary>Whole VND between 1 and <see cref="MaxPaymentAmount"/>.</summary>
    public static decimal Amount(decimal? value)
    {
        var amount = value ?? throw Required("amount", "amount");
        if (amount <= 0 || amount > MaxPaymentAmount || amount != decimal.Truncate(amount))
        {
            throw Invalid("amount", $"The amount must be a whole number of VND between 1 and {Money(MaxPaymentAmount)}.");
        }
        return amount;
    }

    public static string Method(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? throw Required("method", "payment method")
            : Methods.FirstOrDefault(m => string.Equals(m, value.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw Invalid("method", "The payment method must be Cash or BankTransfer.");

    /// <summary>
    /// Bank transfers need the bank's reference (letters, digits and . _ / - only). Cash has no transaction code, so
    /// anything sent with a cash payment is ignored.
    /// </summary>
    public static string? Reference(string? value, string method)
    {
        if (method == PaymentMethod.Cash)
        {
            return null;
        }
        var reference = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (reference is null)
        {
            return method == PaymentMethod.BankTransfer ? throw Required("referenceCode", "transfer reference") : null;
        }
        if (reference.Length < MinReferenceLength || reference.Length > MaxReferenceLength
            || !reference.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '/' or '-'))
        {
            throw Invalid("referenceCode", $"The reference must be {MinReferenceLength}-{MaxReferenceLength} letters, digits or . _ / -");
        }
        return reference;
    }

    /// <summary>Defaults to now; cannot be in the future nor more than a year back.</summary>
    public static DateTime PaidAt(DateTime? value, DateTime now)
    {
        if (value is not { } paidAt)
        {
            return now;
        }
        var utc = paidAt.Kind == DateTimeKind.Local ? paidAt.ToUniversalTime() : DateTime.SpecifyKind(paidAt, DateTimeKind.Utc);
        if (utc > now.AddMinutes(5))
        {
            throw Invalid("paidAt", "The payment date cannot be in the future.");
        }
        if (utc < now.AddDays(-MaxBackdateDays))
        {
            throw Invalid("paidAt", $"The payment date cannot be more than {MaxBackdateDays} days ago.");
        }
        return utc;
    }

    public static string Money(decimal amount) => $"{amount.ToString("N0", Vietnamese)} đ";

    public static BusinessException Required(string field, string label) =>
        new(ErrorKind.Validation, "MSG02", $"The {label} field is required.", field);

    public static BusinessException Invalid(string field, string message) =>
        new(ErrorKind.Validation, "MSG03", message, field);

    public static BusinessException DueClosed(MonthlyDue due) => due.Status == MonthlyDueStatus.Cancelled
        ? new BusinessException(ErrorKind.Conflict, "DUE_CANCELLED", "This monthly due has been cancelled.")
        : new BusinessException(ErrorKind.Conflict, "DUE_ALREADY_PAID", "This monthly due is already fully paid.");

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex PeriodPattern();
}
