using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Persistence;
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
    public const int MaxSpecialtyLength = 80;

    /// <summary>
    /// Saves. The checks run before saving, so a request at the same moment (two tabs) can still hit a unique index: the
    /// same login twice in one owner's roster becomes MSG04, any other duplicate (two pending invitations, the same
    /// account created twice) CONCURRENCY_CONFLICT, instead of a server error.
    /// </summary>
    public static async Task SaveAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception))
        {
            throw Duplicate(exception);
        }
    }

    public static bool IsDuplicate(DbUpdateException exception)
    {
        var message = exception.InnerException?.Message ?? string.Empty;
        return message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
               || message.Contains("UNIQUE constraint", StringComparison.OrdinalIgnoreCase);
    }

    public static BusinessException Duplicate(DbUpdateException exception)
    {
        var message = exception.InnerException?.Message ?? string.Empty;
        // SQL Server names the index; SQLite (tests) names the columns.
        return message.Contains("UX_Technicians_OwnerId_UserId", StringComparison.OrdinalIgnoreCase)
               || message.Contains("Technicians.UserId", StringComparison.OrdinalIgnoreCase)
            ? new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "email")
            : new BusinessException(ErrorKind.Conflict, "CONCURRENCY_CONFLICT",
                "Dữ liệu vừa được thay đổi bởi một thao tác khác. Vui lòng tải lại trang và thử lại.");
    }

    /// <summary>
    /// The profile a new technician enters on the invitation page. Name and phone follow the UC-08 rules of My profile
    /// (<see cref="PersonInfoRules"/>), so the technician can later save My profile without changing them.
    /// </summary>
    public static (string FullName, string Phone, string Specialty) ValidateInfo(string? fullName, string? phone, string? specialty)
    {
        var name = PersonInfoRules.CollapseSpaces(fullName);
        if (string.IsNullOrEmpty(name))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("họ tên"), "fullName");
        }
        if (PersonInfoRules.NameProblem(name, "Họ tên") is { } problem)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", problem, "fullName");
        }
        return (name, ValidatePhone(phone), ValidateSpecialty(specialty));
    }

    /// <summary>Normalized Vietnamese phone (UC-08 rule); MSG02 when missing, MSG03 when invalid.</summary>
    public static string ValidatePhone(string? phone)
    {
        var number = PersonInfoRules.NormalizePhone(phone)
            ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("số điện thoại"), "phone");
        return PersonInfoRules.IsValidPhone(number)
            ? number
            : throw new BusinessException(ErrorKind.Validation, "MSG03", PersonInfoRules.InvalidPhoneMessage, "phone");
    }

    /// <summary>Specialty with spaces collapsed, at most 80 characters; MSG02 when missing, MSG03 when too long.</summary>
    public static string ValidateSpecialty(string? specialty)
    {
        var value = PersonInfoRules.CollapseSpaces(specialty);
        if (string.IsNullOrEmpty(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("chuyên môn"), "specialty");
        }
        return value.Length <= MaxSpecialtyLength ? value : throw Invalid("specialty");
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

    public static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);

}
