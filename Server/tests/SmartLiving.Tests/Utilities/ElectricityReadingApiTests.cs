using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Billing;
using Xunit;

namespace SmartLiving.Tests.Utilities;

public sealed class ElectricityReadingApiTests(BillingApiFactory factory) : IClassFixture<BillingApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();
    private static string Period => VietnamTime.DateOf(DateTime.UtcNow).ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private static string PreviousPeriod => VietnamTime.DateOf(DateTime.UtcNow).AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body = null, string? email = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await factory.TokenAsync(client, email ?? BillingApiFactory.OwnerEmail));
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }
    private Task<HttpResponseMessage> Record(Guid room, decimal previous = 100, decimal current = 150, string? period = null) =>
        Send(HttpMethod.Post, "/api/v1/utility/readings/electricity", new { roomId = room, periodMonth = period ?? Period, previousIndex = previous, currentIndex = current, note = "Kiểm thử", photoUrl = "https://example.com/meter.jpg" });

    [Fact]
    public async Task RecordPersistsHistoryAndCorrectionPreservesMetadata()
    {
        var t = await factory.NewTenancyAsync();
        var created = await Data(await Record(t.RoomId));
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal(50, created.GetProperty("consumption").GetDecimal());
        Assert.Equal("Kiểm thử", created.GetProperty("note").GetString());
        var history = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings?roomId={t.RoomId}&periodMonth={Period}"));
        Assert.Single(history.EnumerateArray());
        var corrected = await Data(await Send(HttpMethod.Put, $"/api/v1/utility/readings/electricity/{id}",
            new { roomId = t.RoomId, periodMonth = Period, previousIndex = 100, currentIndex = 160, note = "Đã đối chiếu" }));
        Assert.Equal(60, corrected.GetProperty("consumption").GetDecimal());
        var loaded = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings/{id}"));
        Assert.Equal("Đã đối chiếu", loaded.GetProperty("note").GetString());
        // BR-27: the correction is audit-logged with the old and the new index; the first recording is not a correction.
        using var scope = factory.Services.CreateScope();
        var audit = await scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>().Set<AuditLog>()
            .SingleAsync(a => a.EntityId == id.ToString() && a.Action == "METER_READING_CORRECTED");
        Assert.Contains("100 → 150", audit.Detail, StringComparison.Ordinal);
        Assert.Contains("100 → 160", audit.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OwnerCannotReadOrWriteAnotherOwnersRoomAndResidentCannotWrite()
    {
        var t = await factory.NewTenancyAsync(otherOwner: true);
        Assert.Equal(HttpStatusCode.NotFound, (await Record(t.RoomId)).StatusCode);
        var id = await factory.AddReadingAsync(t.RoomId, UtilityType.Electricity, Period, 100, 150);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"/api/v1/utility/readings/{id}")).StatusCode);
        var mine = await Data(await Send(HttpMethod.Get, "/api/v1/utility/readings"));
        Assert.DoesNotContain(mine.EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
        var resident = await factory.NewTenancyAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "/api/v1/utility/readings/electricity",
            new { roomId = resident.RoomId, periodMonth = Period, previousIndex = 0, currentIndex = 1 }, resident.ResidentEmail)).StatusCode);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(100, 99)]
    [InlineData(0, 1.234)]
    [InlineData(0, 10000000000)]
    public async Task RejectInvalidIndices(decimal previous, decimal current)
    {
        var t = await factory.NewTenancyAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await Record(t.RoomId, previous, current)).StatusCode);
    }

    [Fact]
    public async Task RejectDuplicateFuturePeriodAndBrokenIndexChain()
    {
        var t = await factory.NewTenancyAsync();
        await Data(await Record(t.RoomId, 100, 150, PreviousPeriod));
        Assert.Equal(HttpStatusCode.Conflict, (await Record(t.RoomId, 100, 150, PreviousPeriod)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Record(t.RoomId, 140, 170)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Record(t.RoomId, period: "2099-01")).StatusCode);
        await Data(await Record(t.RoomId, 150, 180));
    }

    [Fact]
    public async Task ANewMeterStartsTheChainAgainWithTheOldMetersFinalIndexNoted()
    {
        var t = await factory.NewTenancyAsync();
        await Data(await Record(t.RoomId, 100, 150, PreviousPeriod));
        var replaced = new { roomId = t.RoomId, periodMonth = Period, previousIndex = 0, currentIndex = 42, meterReplaced = true };
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/v1/utility/readings/electricity", replaced)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Record(t.RoomId, 0, 42)).StatusCode);

        var reading = await Data(await Send(HttpMethod.Post, "/api/v1/utility/readings/electricity",
            new { roomId = t.RoomId, periodMonth = Period, previousIndex = 0, currentIndex = 42, meterReplaced = true,
                note = "Thay công tơ ngày 10, công tơ cũ chốt 163" }));
        Assert.Equal(42m, reading.GetProperty("consumption").GetDecimal());
    }

    [Fact]
    public async Task CorrectionCannotBreakFollowingPeriod()
    {
        var t = await factory.NewTenancyAsync();
        var prior = await Data(await Record(t.RoomId, 100, 150, PreviousPeriod));
        await Data(await Record(t.RoomId, 150, 180));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put,
            $"/api/v1/utility/readings/electricity/{prior.GetProperty("id").GetGuid()}",
            new { roomId = t.RoomId, periodMonth = PreviousPeriod, previousIndex = 100, currentIndex = 160 })).StatusCode);
    }

    [Fact]
    public async Task ConcurrentBillingAndCorrectionCannotSilentlyOverwriteEachOther()
    {
        var t = await factory.NewTenancyAsync();
        var id = (await Data(await Record(t.RoomId))).GetProperty("id").GetGuid();
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var a = first.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var b = second.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var original = await a.MeterReadings.SingleAsync(r => r.Id == id);
        var billed = await b.MeterReadings.SingleAsync(r => r.Id == id);
        billed.MarkBilled();
        await b.SaveChangesAsync();
        original.Correct(100, 160, null, null);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => a.SaveChangesAsync());
    }

    [Fact]
    public async Task ElectricityFeedsConfiguredRateAndBillLocksReadingUntilVoided()
    {
        var t = await factory.NewTenancyAsync(withRates: false);
        var today = VietnamTime.DateOf(DateTime.UtcNow);
        await factory.AddRateAsync(t.HouseId, UtilityType.Water, 15_000m, new DateOnly(today.Year, today.Month, 1).AddMonths(-6));
        var row = await Data(await Record(t.RoomId));
        await factory.AddReadingAsync(t.RoomId, UtilityType.Water, Period, 0, 0);
        var rates = await Send(HttpMethod.Put, "/api/v1/tariffs", new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 4200, effectiveFrom = Period });
        await Data(rates);
        var preview = await Data(await Send(HttpMethod.Get, $"/api/v1/invoices/charges?periodMonth={Period}&roomId={t.RoomId}"));
        Assert.Equal(210000, preview[0].GetProperty("totalAmount").GetDecimal());
        var bill = await Data(await Send(HttpMethod.Post, "/api/v1/invoices", new { roomId = t.RoomId, periodMonth = Period }));
        var id = row.GetProperty("id").GetGuid();
        Assert.True(await factory.IsBilledAsync(id));
        var input = new { roomId = t.RoomId, periodMonth = Period, previousIndex = 100, currentIndex = 160 };
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, $"/api/v1/utility/readings/electricity/{id}", input)).StatusCode);
        await Data(await Send(HttpMethod.Post, $"/api/v1/invoices/{bill.GetProperty("id").GetGuid()}/void", new { reason = "Đối chiếu chỉ số nhập sai" }));
        await Data(await Send(HttpMethod.Put, $"/api/v1/utility/readings/electricity/{id}", input));
    }

    [Fact]
    public async Task TransferPersistsBothBaselinesAtomicallyAndBillingCountsClosingOnlyOnce()
    {
        var (from, to) = await factory.NewTransferAsync();
        Guid destination;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var stay = await db.Occupancies.SingleAsync(o => o.RoomId == to.RoomId);
            var source = await db.Occupancies.SingleAsync(o => o.Id == stay.TransferredFromId);
            stay.CheckIn(source.CheckOutDate!.Value, DateTime.UtcNow);
            await db.SaveChangesAsync();
            destination = stay.Id;
        }
        var input = new { destinationOccupancyId = destination, sourcePreviousIndex = 100, sourceClosingIndex = 140, destinationStartingIndex = 200 };
        var result = await Data(await Send(HttpMethod.Post, "/api/v1/utility/readings/electricity/transfers", input));
        Assert.Equal(2, result.GetArrayLength());
        Assert.Equal(0, result[1].GetProperty("consumption").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "/api/v1/utility/readings/electricity/transfers", input)).StatusCode);
        await Data(await Record(to.RoomId, 200, 230));
        await factory.AddReadingAsync(to.RoomId, UtilityType.Water, Period, 0, 0);
        var preview = await Data(await Send(HttpMethod.Get, $"/api/v1/invoices/charges?periodMonth={Period}&roomId={to.RoomId}"));
        Assert.Equal(70 * 3500, preview[0].GetProperty("totalAmount").GetDecimal());
        var oldRows = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings?roomId={from.RoomId}&periodMonth={Period}"));
        Assert.Single(oldRows.EnumerateArray());
        var startingId = result[1].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, $"/api/v1/utility/readings/electricity/{startingId}",
            new { roomId = to.RoomId, periodMonth = Period, previousIndex = 201, currentIndex = 201 })).StatusCode);
    }

    [Fact]
    public async Task FailedTransferDoesNotSaveSourceClosing()
    {
        var (from, to) = await factory.NewTransferAsync();
        Guid destination;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var stay = await db.Occupancies.SingleAsync(o => o.RoomId == to.RoomId);
            var source = await db.Occupancies.SingleAsync(o => o.Id == stay.TransferredFromId);
            stay.CheckIn(source.CheckOutDate!.Value, DateTime.UtcNow);
            await db.SaveChangesAsync();
            destination = stay.Id;
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/v1/utility/readings/electricity/transfers",
            new { destinationOccupancyId = destination, sourcePreviousIndex = 100, sourceClosingIndex = 140, destinationStartingIndex = -1 })).StatusCode);
        var rows = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings?roomId={from.RoomId}"));
        Assert.Empty(rows.EnumerateArray());
    }
}
