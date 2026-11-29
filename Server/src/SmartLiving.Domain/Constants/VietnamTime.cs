namespace SmartLiving.Domain.Constants;

/// <summary>
/// The calendar the business runs on. Moments are stored in UTC; "today", a date left empty and the day something ended
/// are those of Vietnam (UTC+7, no daylight saving). Taking them from UTC would start every day at 07:00.
/// </summary>
public static class VietnamTime
{
    public static DateOnly DateOf(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(7));
}
