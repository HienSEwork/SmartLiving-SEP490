using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>Text helpers and the MSG03 error shared by the FE-02 use cases; name and phone rules live in <see cref="PersonInfoRules"/>.</summary>
internal static class ProfileValidation
{
    private const string Msg03 = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";

    /// <summary>0 + 9 digits, or +84 + 9 digits.</summary>
    public static bool IsValidPhone(string phone) => PersonInfoRules.IsValidPhone(phone);

    /// <summary>Trims and removes the separators people commonly type (spaces, dots, dashes); null when empty.</summary>
    public static string? NormalizePhone(string? phone) => PersonInfoRules.NormalizePhone(phone);

    /// <summary>Trims and collapses runs of whitespace into one space; null stays null.</summary>
    public static string? CollapseSpaces(string? value) => PersonInfoRules.CollapseSpaces(value);

    public static BusinessException Invalid(string field, string message = Msg03) =>
        new(ErrorKind.Validation, "MSG03", message, field);
}
