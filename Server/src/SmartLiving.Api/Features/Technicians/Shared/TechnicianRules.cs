using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Input rules and Report 3 messages shared by the FE-14 use cases.</summary>
internal static class TechnicianRules
{
    // Messages from Report 3 §5.3.
    public static string Msg02(string label) => $"The {label} field is required.";
    public const string Msg03 = "Invalid input. Please check again.";
    public const string Msg04 = "This record already exists.";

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
