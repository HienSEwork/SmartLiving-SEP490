using System.Net.Mail;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Input rules and Report 3 messages shared by the FE-14 use cases.</summary>
internal static class TechnicianRules
{
    // Messages from Report 3 §5.3.
    public static string Msg02(string label) => $"Vui lòng nhập {label}.";
    public const string Msg03 = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
    public const string Msg04 = "Dữ liệu này đã tồn tại.";

    public static (string FullName, string Phone, string Specialty) ValidateInfo(string? fullName, string? phone, string? specialty)
    {
        var name = Required(fullName, "fullName", "full name", 150);
        var number = Required(phone, "phone", "phone", 20);
        if (!IsValidPhone(number))
        {
            throw Invalid("phone");
        }
        return (name, number, Required(specialty, "specialty", "specialty", 80));
    }

    public static string? OneOf(string? value, IReadOnlyList<string> allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase))
               ?? throw Invalid(field);
    }

    /// <summary>Trimmed, lower-case email; MSG02 when missing, MSG03 when it is not an address.</summary>
    public static string NormalizeEmail(string? email, string field)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("email"), field);
        }
        var normalized = User.NormalizeEmail(email);
        return normalized.Length <= 254 && MailAddress.TryCreate(normalized, out var parsed) && parsed.Address == normalized
            ? normalized
            : throw Invalid(field);
    }

    /// <summary>
    /// Same rule and codes as the password of every other account (BR-03, Auth): 8–128 characters with letters and numbers.
    /// Repeated here because one feature may not call another; keep both in step.
    /// </summary>
    public static void ValidateNewPassword(string? password, string? confirmation)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("password"), "password");
        }
        if (password.Length is < 8 or > 128 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_POLICY",
                "Password must be at least 8 characters and contain both letters and numbers.", "password");
        }
        if (password != confirmation)
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_MISMATCH", "Mật khẩu xác nhận không khớp.", "confirmPassword");
        }
    }

    /// <summary>One answer for an unknown, used, revoked or expired link, so tokens cannot be probed.</summary>
    public static BusinessException InvalidInvitation() =>
        new(ErrorKind.Validation, "INVITATION_INVALID",
            "The invitation link is invalid, already used or expired. Ask the owner to send a new invitation.", "token");

    public static BusinessException DuplicatePhone() => new(ErrorKind.Conflict, "MSG04", Msg04, "phone");

    public static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);

    private static bool IsValidPhone(string phone) =>
        phone.Length is >= 8 and <= 15 && phone.Select((c, i) => char.IsDigit(c) || (i == 0 && c == '+')).All(ok => ok);

    private static string Required(string? value, string field, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02(label), field);
        }
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? throw Invalid(field) : trimmed;
    }
}
