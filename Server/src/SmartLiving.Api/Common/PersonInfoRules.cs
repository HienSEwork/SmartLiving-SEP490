using System.Globalization;

namespace SmartLiving.Api.Common;

/// <summary>
/// UC-08 rules for a person's name and phone. Every form that enters them for an account (My profile, the technician invitation)
/// uses these, so a value accepted once is never refused later on My profile.
/// </summary>
public static class PersonInfoRules
{
    public const int MinNameLength = 2;
    public const int MaxNameLength = 150;

    private static readonly HashSet<char> NameSymbols = [' ', '.', ',', '\'', '(', ')', '&', '-'];

    /// <summary>Trims and collapses runs of whitespace into one space; null stays null.</summary>
    public static string? CollapseSpaces(string? value) =>
        value is null ? null : string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Trims and removes the separators people commonly type (spaces, dots, dashes); null when empty.</summary>
    public static string? NormalizePhone(string? phone) =>
        string.IsNullOrWhiteSpace(phone) ? null : string.Concat(phone.Where(c => c is not (' ' or '.' or '-')));

    /// <summary>Vietnamese number: 0 + 9 digits, or +84 + 9 digits (after <see cref="NormalizePhone"/>).</summary>
    public static bool IsValidPhone(string phone) =>
        (phone.Length == 10 && phone[0] == '0' && phone.All(char.IsAsciiDigit))
        || (phone.Length == 12 && phone.StartsWith("+84", StringComparison.Ordinal) && phone[3..].All(char.IsAsciiDigit));

    public const string InvalidPhoneMessage = "Số điện thoại Việt Nam: 0 hoặc +84 theo sau là 9 chữ số.";

    /// <summary>
    /// Why a non-empty name (after <see cref="CollapseSpaces"/>) is refused, or null when it is valid: 2-150 characters, at least
    /// one letter, only letters, digits, spaces and . , ' ( ) &amp; - (business names).
    /// </summary>
    public static string? NameProblem(string name, string label)
    {
        if (name.Length is < MinNameLength or > MaxNameLength)
        {
            return $"{label} phải dài {MinNameLength}-{MaxNameLength} ký tự.";
        }
        var allowed = name.All(c => char.IsLetterOrDigit(c)
                                    || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
                                    || NameSymbols.Contains(c));
        return allowed && name.Any(char.IsLetter) ? null : $"{label} chỉ gồm chữ, số, khoảng trắng và các ký tự . , ' ( ) & -";
    }
}
