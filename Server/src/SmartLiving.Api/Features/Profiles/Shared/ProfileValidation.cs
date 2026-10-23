using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>Text helpers and the MSG03 error shared by the FE-02 use cases.</summary>
internal static class ProfileValidation
{
    private const string Msg03 = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";

    /// <summary>0 + 9 digits, or +84 + 9 digits.</summary>
    public static bool IsValidPhone(string phone) =>
        (phone.Length == 10 && phone[0] == '0' && phone.All(char.IsAsciiDigit))
        || (phone.Length == 12 && phone.StartsWith("+84", StringComparison.Ordinal) && phone[3..].All(char.IsAsciiDigit));

    /// <summary>Trims and removes the separators people commonly type (spaces, dots, dashes); null when empty.</summary>
    public static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }
        return string.Concat(phone.Where(c => c is not (' ' or '.' or '-')));
    }

    /// <summary>Trims and collapses runs of whitespace into one space; null stays null.</summary>
    public static string? CollapseSpaces(string? value) =>
        value is null ? null : string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static BusinessException Invalid(string field, string message = Msg03) =>
        new(ErrorKind.Validation, "MSG03", message, field);
}
