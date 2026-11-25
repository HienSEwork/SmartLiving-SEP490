using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Input rules, Report 3 messages and hashing helpers shared by the FE-01 use cases.</summary>
internal static class AuthRules
{
    // Messages from Report 3 §5.3.
    public static string Msg02(string label) => $"Vui lòng nhập {label}.";
    public const string Msg03 = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
    public const string Msg04 = "Dữ liệu này đã tồn tại.";
    public const string Msg07 = "Email hoặc mật khẩu không đúng.";
    public const string Msg09 = "Mã OTP không đúng hoặc đã hết hạn.";
    private const string PasswordPolicy = "Password must be at least 8 characters and contain both letters and numbers.";

    public static string Required(string? value, string field, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02(label), field);
        }
        return value.Trim();
    }

    public static string ValidEmail(string? value)
    {
        var email = User.NormalizeEmail(Required(value, "email", "email"));
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !email.Contains('.', StringComparison.Ordinal))
        {
            throw Invalid("email");
        }
        return email;
    }

    public static bool IsValidPhone(string phone) =>
        phone.Length is >= 8 and <= 15 && phone.Select((c, i) => char.IsDigit(c) || (i == 0 && c == '+')).All(ok => ok);

    /// <summary>BR-03: at least 8 characters with both letters and numbers.</summary>
    public static void ValidateNewPassword(string? password, string? confirmation, string field)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("password"), field);
        }
        if (password.Length is < 8 or > 128 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_POLICY", PasswordPolicy, field);
        }
        if (password != confirmation)
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_MISMATCH", "Mật khẩu xác nhận không khớp.", "confirmPassword");
        }
    }

    public static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);

    public static BusinessException OtpFailed() => new(ErrorKind.Validation, "MSG09", Msg09, "code");

    /// <summary>Too many wrong passwords (login or change password): no password is checked until the lockout ends.</summary>
    public static BusinessException TemporarilyLocked(User user, DateTime now)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((user.LockoutEndsAt!.Value - now).TotalMinutes));
        return new BusinessException(ErrorKind.Forbidden, "ACCOUNT_TEMPORARILY_LOCKED",
            $"Bạn đã nhập sai quá nhiều lần. Vui lòng thử lại sau {minutes} phút hoặc đặt lại mật khẩu.");
    }

    public static BusinessException SessionInvalid() =>
        new(ErrorKind.Unauthorized, "UNAUTHORIZED", "Phiên đăng nhập không còn hiệu lực. Vui lòng đăng nhập lại.");

    public static string Sha256(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
