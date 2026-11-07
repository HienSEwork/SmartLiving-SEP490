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
    /// <summary>The owner can remind a resident about the same due at most once in this many hours.</summary>
    public const int RemindCooldownHours = 24;

    // Receiving bank account of a Mini-House.
    public const int MinBankNameLength = 2;
    public const int MaxBankNameLength = 100;
    public const int MinAccountNumberLength = 6;
    public const int MaxAccountNumberLength = 20;
    public const int MinAccountHolderLength = 2;
    public const int MaxAccountHolderLength = 100;
    public const int MaxAccountNoteLength = 200;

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

    public static string? ReportReference(string? value, string method, bool hasReceipt)
    {
        if (method == PaymentMethod.BankTransfer && hasReceipt && string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (method == PaymentMethod.BankTransfer && string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02",
                "Gửi ảnh biên lai hoặc nhập mã giao dịch để chủ nhà xác nhận.", "referenceCode");
        }
        return Reference(value, method);
    }

    public static BusinessException NoAccount() =>
        new(ErrorKind.Validation, "MSG03", "Chủ nhà chưa cài tài khoản nhận tiền. Hãy trả tiền mặt hoặc hỏi chủ nhà trước khi chuyển khoản.", "method");

    public static BusinessException Required(string field, string label) =>
        new(ErrorKind.Validation, "MSG02", $"The {label} field is required.", field);

    public static BusinessException Invalid(string field, string message) =>
        new(ErrorKind.Validation, "MSG03", message, field);

    public static BusinessException DueClosed(MonthlyDue due) => due.Status == MonthlyDueStatus.Cancelled
        ? new BusinessException(ErrorKind.Conflict, "DUE_CANCELLED", "This monthly due has been cancelled.")
        : new BusinessException(ErrorKind.Conflict, "DUE_ALREADY_PAID", "This monthly due is already fully paid.");

    /// <summary>Bank name on one line, e.g. "Vietcombank" or "MB Bank".</summary>
    public static string BankName(string? value)
    {
        var name = Collapse(value) ?? throw Required("bankName", "bank name");
        return name.Length is >= MinBankNameLength and <= MaxBankNameLength
            ? name
            : throw Invalid("bankName", $"The bank name must be {MinBankNameLength}-{MaxBankNameLength} characters.");
    }

    /// <summary>Account number: digits only (spaces and dots typed for readability are removed).</summary>
    public static string AccountNumber(string? value)
    {
        var raw = value?.Replace(" ", string.Empty, StringComparison.Ordinal).Replace(".", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
        if (string.IsNullOrEmpty(raw))
        {
            throw Required("accountNumber", "account number");
        }
        return raw.All(char.IsAsciiDigit) && raw.Length is >= MinAccountNumberLength and <= MaxAccountNumberLength
            ? raw
            : throw Invalid("accountNumber", $"The account number must be {MinAccountNumberLength}-{MaxAccountNumberLength} digits.");
    }

    /// <summary>Account holder as the bank prints it: upper case without Vietnamese accents ("Nguyễn Văn A" → "NGUYEN VAN A").</summary>
    public static string AccountHolder(string? value)
    {
        var name = Collapse(value) ?? throw Required("accountHolder", "account holder");
        var plain = RemoveAccents(name).ToUpperInvariant();
        if (plain.Length is < MinAccountHolderLength or > MaxAccountHolderLength || !plain.All(c => c is ' ' || char.IsAsciiLetter(c)))
        {
            throw Invalid("accountHolder", $"The account holder must be {MinAccountHolderLength}-{MaxAccountHolderLength} letters.");
        }
        return plain;
    }

    public static string? AccountNote(string? value)
    {
        var note = Collapse(value);
        return note is null || note.Length <= MaxAccountNoteLength
            ? note
            : throw Invalid("note", $"The note can have at most {MaxAccountNoteLength} characters.");
    }

    /// <summary>Trims, joins the lines and collapses repeated spaces; null when nothing is left.</summary>
    private static string? Collapse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string RemoveAccents(string value)
    {
        var decomposed = value.Replace('đ', 'd').Replace('Đ', 'D').Normalize(System.Text.NormalizationForm.FormD);
        return new string(decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray())
            .Normalize(System.Text.NormalizationForm.FormC);
    }

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex PeriodPattern();
}
