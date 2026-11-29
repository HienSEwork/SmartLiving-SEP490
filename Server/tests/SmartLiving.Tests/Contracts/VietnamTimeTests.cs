using System.Globalization;
using SmartLiving.Domain.Constants;
using Xunit;

namespace SmartLiving.Tests.Contracts;

/// <summary>"Today" is the day in Vietnam: it turns at midnight there (17:00 UTC), not at 07:00.</summary>
public sealed class VietnamTimeTests
{
    [Theory]
    [InlineData("2026-11-29T16:59:59Z", "2026-11-29")]
    [InlineData("2026-11-29T17:00:00Z", "2026-11-30")]
    [InlineData("2026-11-29T20:30:00Z", "2026-11-30")]
    [InlineData("2026-12-31T18:00:00Z", "2027-01-01")]
    public void TheDayStartsAtMidnightInVietnam(string utc, string day)
    {
        var moment = DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);

        Assert.Equal(DateOnly.Parse(day, CultureInfo.InvariantCulture), VietnamTime.DateOf(moment));
    }
}
