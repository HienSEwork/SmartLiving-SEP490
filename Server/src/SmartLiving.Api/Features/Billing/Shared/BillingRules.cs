using System.Globalization;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 input rules and texts shared by the utility billing use cases (BR-26 … BR-30).</summary>
public static class BillingRules
{
    /// <summary>A bill can be generated for the current month or up to this many months back.</summary>
    public const int MaxMonthsBack = 12;
    /// <summary>Day of the next month a bill is due when the room has no active contract.</summary>
    public const int DefaultDueDay = 5;
    /// <summary>Sanity limits in VND per kWh / m³ (a typo such as an extra zero is refused, BR-28).</summary>
    public const decimal MaxElectricityPrice = 20_000m;
    public const decimal MaxWaterPrice = 200_000m;
    /// <summary>A new rate can start up to this many months back (readings not billed yet) or ahead.</summary>
    public const int MaxRateMonthsAround = 12;

    public static readonly string[] UtilityTypes = [UtilityType.Electricity, UtilityType.Water];

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static string Unit(string utilityType) => utilityType == UtilityType.Water ? "m³" : "kWh";

    public static string StoredUnit(string utilityType) => utilityType == UtilityType.Water ? "m3" : "kWh";

    public static string Label(string utilityType) => utilityType == UtilityType.Water ? "nước" : "điện";

    public static decimal MaxPrice(string utilityType) => utilityType == UtilityType.Water ? MaxWaterPrice : MaxElectricityPrice;

    public static string Number(decimal value) => value.ToString("#,##0.##", Vietnamese);

    public static string Money(decimal amount) => $"{amount.ToString("N0", Vietnamese)} đ";

    public static string PeriodLabel(string period) => period.Length == 7 ? $"{period[5..]}/{period[..4]}" : period;

    /// <summary>Electricity or Water (case-insensitive).</summary>
    public static string Type(string? value, string field = "utilityType")
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Required(field, "Vui lòng chọn loại (điện hoặc nước).");
        }
        return UtilityTypes.FirstOrDefault(t => string.Equals(t, value.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw Invalid(field, "Loại phải là điện hoặc nước.");
    }

    /// <summary>Required <c>yyyy-MM</c> billing period: not in the future and at most <see cref="MaxMonthsBack"/> months back.</summary>
    public static (string Period, DateOnly Start, DateOnly End) Period(string? value, DateOnly today, string field = "periodMonth")
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Required(field, "Vui lòng chọn kỳ hóa đơn.");
        }
        if (!DateOnly.TryParseExact(value.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
        {
            throw Invalid(field, "Kỳ hóa đơn không hợp lệ (định dạng tháng/năm).");
        }
        var current = new DateOnly(today.Year, today.Month, 1);
        if (start > current)
        {
            throw Invalid(field, "Không thể lập hóa đơn cho kỳ chưa đến.");
        }
        if (start < current.AddMonths(-MaxMonthsBack))
        {
            throw Invalid(field, $"Chỉ lập hóa đơn được tối đa {MaxMonthsBack} tháng trước.");
        }
        return (start.ToString("yyyy-MM", CultureInfo.InvariantCulture), start, start.AddMonths(1).AddDays(-1));
    }

    /// <summary>Optional <c>yyyy-MM</c> filter.</summary>
    public static string? OptionalPeriod(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return DateOnly.TryParseExact(value.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
            ? start.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : throw Invalid(field, "Kỳ không hợp lệ (định dạng tháng/năm).");
    }

    public static BusinessException Required(string field, string message) => new(ErrorKind.Validation, "MSG02", message, field);

    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "MSG03", message, field);

    public static BusinessException Conflict(string code, string message, string? field = null) => new(ErrorKind.Conflict, code, message, field);
}
