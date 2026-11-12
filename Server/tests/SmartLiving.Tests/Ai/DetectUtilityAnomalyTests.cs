using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Api.Features.Ai;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Maintenance;
using Xunit;

namespace SmartLiving.Tests.Ai;

public sealed class DetectUtilityAnomalyTests(AiApiFixture fx) : IClassFixture<AiApiFixture>
{
    private static readonly DateTime Since = DateTime.UtcNow.AddDays(-1);

    private static string MonthsAgo(int months) =>
        DateTime.UtcNow.AddMonths(-months).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> work)
    {
        await fx.Base.SeedAsync();
        using var scope = fx.App.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private Task<Guid> NewRoom(string code) => Db(async db =>
    {
        var room = new Room(Guid.NewGuid(), MaintenanceApiFactory.MiniHouseId, code, 2, 20, 3_000_000, 2, DateTime.UtcNow);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room.Id;
    });

    private Task<List<Guid>> Readings(Guid roomId, string type, params (string Period, decimal Use)[] values) => Db(async db =>
    {
        var ids = new List<Guid>();
        decimal index = 1000;
        foreach (var (period, use) in values)
        {
            var reading = new MeterReading(Guid.NewGuid(), roomId, type, period, ReadingKind.Periodic, index, index + use,
                DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow);
            index += use;
            db.MeterReadings.Add(reading);
            ids.Add(reading.Id);
        }
        await db.SaveChangesAsync();
        return ids;
    });

    private async Task<AnomalyRun> Run()
    {
        await fx.Base.SeedAsync();
        using var scope = fx.App.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DetectUtilityAnomalyHandler>().HandleAsync(Since, CancellationToken.None);
    }

    private Task<List<AiAnomalyAlert>> AlertsOf(Guid roomId) =>
        Db(db => db.AiAnomalyAlerts.AsNoTracking().Where(a => a.RoomId == roomId).ToListAsync());

    [Fact]
    public async Task AnUnusuallyHighReadingRaisesOneAlertAndNotifiesOwnerAndResident()
    {
        var ids = await Readings(MaintenanceApiFactory.RoomA101, UtilityType.Electricity,
            (MonthsAgo(3), 150), (MonthsAgo(2), 140), (MonthsAgo(1), 150), (MonthsAgo(0), 330));

        await Run();
        await Run();

        var alert = Assert.Single(await AlertsOf(MaintenanceApiFactory.RoomA101));
        Assert.Equal(ids[^1], alert.MeterReadingId);
        Assert.Equal(150m, alert.BaselineValue);
        Assert.Equal(330m, alert.CurrentValue);
        Assert.Equal(120m, alert.DeviationPercent);
        Assert.Equal(AlertSeverity.High, alert.Severity);
        Assert.Equal(AlertStatus.Open, alert.Status);
        var notified = await Db(db => db.Notifications.AsNoTracking().Where(n => n.ReferenceId == alert.Id).Select(n => n.UserId).ToListAsync());
        Assert.Contains(DatabaseInitializer.DemoIds.Owner, notified);
        Assert.Contains(DatabaseInitializer.DemoIds.Resident, notified);
    }

    private async Task<Guid> Tenant(Guid roomId, DateOnly movedIn)
    {
        var email = await fx.Base.CreateUserAsync(UserRoles.Resident);
        return await Db(async db =>
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
            var resident = new Resident(Guid.NewGuid(), DatabaseInitializer.DemoIds.Owner, user.Id, "Tenant", Random.Shared.NextInt64(100_000_000_000, 999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture),
                null, email, null, DateTime.UtcNow);
            var stay = new Occupancy(Guid.NewGuid(), roomId, resident.Id, movedIn, false, DateTime.UtcNow);
            stay.CheckIn(movedIn, DateTime.UtcNow);
            db.Residents.Add(resident);
            db.Occupancies.Add(stay);
            await db.SaveChangesAsync();
            return user.Id;
        });
    }

    [Fact]
    public async Task OnlyResidentsWhoLivedThereThatMonthAreNotified()
    {
        var room = await NewRoom("AN-NOTIFY");
        var before = await Tenant(room, new DateOnly(2026, 1, 10));
        var during = await Tenant(room, new DateOnly(2026, 9, 20));
        var after = await Tenant(room, new DateOnly(2026, 10, 1));
        await Readings(room, UtilityType.Water, ("2026-06", 10), ("2026-07", 11), ("2026-08", 10), ("2026-09", 30));

        await Run();

        var alert = Assert.Single(await AlertsOf(room));
        var notified = await Db(db => db.Notifications.AsNoTracking().Where(n => n.ReferenceId == alert.Id).Select(n => n.UserId).ToListAsync());
        Assert.Contains(DatabaseInitializer.DemoIds.Owner, notified);
        Assert.Contains(before, notified);
        Assert.Contains(during, notified);
        Assert.DoesNotContain(after, notified);
    }

    [Fact]
    public async Task ElectricityAndWaterAlertsOfTheSameMonthAreSentAsOneNotification()
    {
        var room = await NewRoom("AN-BOTH");
        var tenant = await Tenant(room, new DateOnly(2026, 1, 10));
        await Readings(room, UtilityType.Electricity, ("2026-06", 110), ("2026-07", 105), ("2026-08", 110), ("2026-09", 875));
        await Readings(room, UtilityType.Water, ("2026-06", 6), ("2026-07", 5), ("2026-08", 6), ("2026-09", 18));

        await Run();

        Assert.Equal(2, (await AlertsOf(room)).Count);
        var ids = (await AlertsOf(room)).Select(a => a.Id).ToList();
        var sent = await Db(db => db.Notifications.AsNoTracking().Where(n => n.ReferenceId != null && ids.Contains(n.ReferenceId.Value)).ToListAsync());
        var mine = Assert.Single(sent, n => n.UserId == tenant);
        Assert.Single(sent, n => n.UserId == DatabaseInitializer.DemoIds.Owner);
        Assert.Contains("điện, nước", mine.Title, StringComparison.Ordinal);
        Assert.Contains("875 kWh", mine.Content, StringComparison.Ordinal);
        Assert.Contains("18 m³", mine.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NormalUsageAndReadingsWithoutEnoughHistoryRaiseNothing()
    {
        var steady = await NewRoom("N201");
        var fresh = await NewRoom("N202");
        await Readings(steady, UtilityType.Water, ("2026-06", 6), ("2026-07", 7), ("2026-08", 6), ("2026-09", 7));
        await Readings(fresh, UtilityType.Electricity, ("2026-08", 100), ("2026-09", 400));

        await Run();

        Assert.Empty(await AlertsOf(steady));
        Assert.Empty(await AlertsOf(fresh));
    }

    [Fact]
    public async Task TheRoomBaselineUsesOnlyEarlierPeriodsInOrder()
    {
        var room = await NewRoom("N203");
        await Readings(room, UtilityType.Electricity, ("2026-05", 90), ("2026-06", 100), ("2026-07", 110), ("2026-08", 105));
        fx.Ai.AnomalyCalls.Clear();

        await Run();

        Assert.Contains(fx.Ai.AnomalyCalls, c => c.SequenceEqual([90m, 100m, 110m, 105m]));
    }

    [Fact]
    public async Task WhenTheAiServiceIsDownNothingIsStoredAndTheNextRunCatchesUp()
    {
        var room = await NewRoom("N204");
        await Readings(room, UtilityType.Water, ("2026-06", 6), ("2026-07", 6), ("2026-08", 7), ("2026-09", 20));

        fx.Ai.AnomalyDown = true;
        var down = await Run();
        fx.Ai.AnomalyDown = false;
        Assert.True(down.AiUnavailable);
        Assert.Empty(await AlertsOf(room));

        var up = await Run();

        Assert.False(up.AiUnavailable);
        Assert.Equal(AlertSeverity.High, Assert.Single(await AlertsOf(room)).Severity);
    }

    [Fact]
    public async Task OnlyPeriodicReadingsAreChecked()
    {
        var room = await NewRoom("N205");
        await Readings(room, UtilityType.Electricity, ("2026-06", 100), ("2026-07", 100), ("2026-08", 100));
        await Db(async db =>
        {
            db.MeterReadings.Add(new MeterReading(Guid.NewGuid(), room, UtilityType.Electricity, "2026-09", ReadingKind.Closing, 2000, 2900,
                DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });

        await Run();

        Assert.Empty(await AlertsOf(room));
    }
}
