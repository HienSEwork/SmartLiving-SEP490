using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Tests.Maintenance;

using Xunit;

namespace SmartLiving.Tests.Billing;

/// <summary>
/// End-to-end tests of FE-09 Utility Billing (UC-39 … UC-44) and of the monthly due (FE-23) charging the issued bill.
/// </summary>
public sealed class BillingApiTests(BillingApiFactory factory) : IClassFixture<BillingApiFactory>
{
    private const decimal Rent = 3_000_000m;
    private const decimal Electricity = 3_500m;
    private const decimal Water = 15_000m;
    private const string Owner = BillingApiFactory.OwnerEmail;

    private readonly HttpClient _client = factory.CreateClient();

    private static readonly DateOnly ThisMonth = new(VietnamTime.DateOf(DateTime.UtcNow).Year, VietnamTime.DateOf(DateTime.UtcNow).Month, 1);
    private static readonly string Period = Month(0);

    private static string Month(int offset) => ThisMonth.AddMonths(offset).ToString("yyyy-MM", CultureInfo.InvariantCulture);

    // ------------------------------------------------------------------ helpers

    private static async Task<JsonElement> Body(HttpResponseMessage response) => (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");

    private static async Task<(string Code, string? Field, string Message)> Error(HttpResponseMessage response)
    {
        var body = await Body(response);
        return (body.GetProperty("code").GetString()!, body.TryGetProperty("field", out var f) ? f.GetString() : null,
            body.GetProperty("message").GetString()!);
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string email, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await factory.TokenAsync(_client, email));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return await _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> Bill(Guid roomId, string? period = null, string email = Owner) =>
        Send(HttpMethod.Post, "/api/v1/invoices", email, new { roomId, periodMonth = period ?? Period });

    private async Task<JsonElement> Charge(BillingApiFactory.Tenancy t, string? period = null) =>
        (await Data(await Send(HttpMethod.Get, $"/api/v1/invoices/charges?periodMonth={period ?? Period}&roomId={t.RoomId}", Owner)))
        .EnumerateArray().Single();

    /// <summary>Electricity 1,000 → 1,150 (150 kWh) and water 40 → 46 (6 m³) of the period.</summary>
    private async Task<(Guid Electricity, Guid Water)> ReadBothAsync(Guid roomId, string? period = null) =>
        (await factory.AddReadingAsync(roomId, UtilityType.Electricity, period ?? Period, 1_000, 1_150),
         await factory.AddReadingAsync(roomId, UtilityType.Water, period ?? Period, 40, 46));

    // ------------------------------------------------------------------ UC-41 calculate

    [Fact]
    public async Task ChargesAreConsumptionTimesTheRateOfThePeriod()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);

        var charge = await Charge(t);

        Assert.Equal("Ready", charge.GetProperty("status").GetString());
        Assert.Equal(150 * Electricity + 6 * Water, charge.GetProperty("totalAmount").GetDecimal());
        var lines = charge.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(["Electricity:150x3500=525000:kWh", "Water:6x15000=90000:m³"], lines
            .Select(l => $"{l.GetProperty("itemType").GetString()}:{l.GetProperty("quantity").GetDecimal():0}x{l.GetProperty("unitPrice").GetDecimal():0}"
                         + $"={l.GetProperty("amount").GetDecimal():0}:{l.GetProperty("unit").GetString()}").Order());
        Assert.Equal(t.ResidentName, charge.GetProperty("residentName").GetString());
        Assert.Equal(0, await factory.InvoiceCountAsync(t.RoomId));     // calculating saves nothing
    }

    [Fact]
    public async Task CalculationFailsWhenAReadingIsMissing()
    {
        var t = await factory.NewTenancyAsync();
        var none = await Charge(t);
        await factory.AddReadingAsync(t.RoomId, UtilityType.Electricity, Period, 0, 10);

        var charge = await Charge(t);
        var bill = await Bill(t.RoomId);

        Assert.Equal("NoReadings", none.GetProperty("status").GetString());
        Assert.Equal("MissingReading", charge.GetProperty("status").GetString());
        Assert.Contains("Chưa có chỉ số nước", charge.GetProperty("reason").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Conflict, bill.StatusCode);
        Assert.Equal("READING_REQUIRED", (await Error(bill)).Code);
        Assert.Equal(0, await factory.InvoiceCountAsync(t.RoomId));
    }

    [Fact]
    public async Task CalculationFailsWhenARateIsMissing()
    {
        var t = await factory.NewTenancyAsync(withRates: false);
        await ReadBothAsync(t.RoomId);

        var charge = await Charge(t);
        var bill = await Bill(t.RoomId);

        Assert.Equal("MissingRate", charge.GetProperty("status").GetString());
        Assert.Contains("Chưa cài đặt đơn giá điện, nước", charge.GetProperty("reason").GetString(), StringComparison.Ordinal);
        Assert.Equal("RATE_REQUIRED", (await Error(bill)).Code);
    }

    [Fact]
    public async Task EachPeriodUsesTheRateInForceThatMonth()
    {
        var t = await factory.NewTenancyAsync();
        await factory.AddRateAsync(t.HouseId, UtilityType.Electricity, 4_000m, ThisMonth);   // new price from this month
        await ReadBothAsync(t.RoomId, Month(-1));
        await factory.AddReadingAsync(t.RoomId, UtilityType.Electricity, Period, 1_150, 1_200);
        await factory.AddReadingAsync(t.RoomId, UtilityType.Water, Period, 46, 50);

        Assert.Equal(150 * Electricity + 6 * Water, (await Charge(t, Month(-1))).GetProperty("totalAmount").GetDecimal());
        Assert.Equal(50 * 4_000m + 4 * Water, (await Charge(t)).GetProperty("totalAmount").GetDecimal());
    }

    [Fact]
    public async Task AnEmptyRoomHasNobodyToBill()
    {
        var t = await factory.NewTenancyAsync(occupied: false);
        await ReadBothAsync(t.RoomId);

        Assert.Equal("NoResident", (await Charge(t)).GetProperty("status").GetString());
        Assert.Equal("NO_RESIDENT", (await Error(await Bill(t.RoomId))).Code);
    }

    // ------------------------------------------------------------------ UC-42 room transfer

    [Fact]
    public async Task AfterATransferTheResidentGetsOneBillWithBothRooms()
    {
        var (from, to) = await factory.NewTransferAsync();
        await factory.AddReadingAsync(from.RoomId, UtilityType.Electricity, Period, 500, 540, ReadingKind.Closing);   // 40 kWh in the old room
        await factory.AddReadingAsync(from.RoomId, UtilityType.Water, Period, 20, 22, ReadingKind.Closing);
        var start = await factory.AddReadingAsync(to.RoomId, UtilityType.Electricity, Period, 800, 800, ReadingKind.Starting);
        await factory.AddReadingAsync(to.RoomId, UtilityType.Electricity, Period, 800, 860);                        // 60 kWh in the new room
        await factory.AddReadingAsync(to.RoomId, UtilityType.Water, Period, 70, 73);

        var oldRoom = await Charge(from);
        var response = await Bill(to.RoomId);

        Assert.Equal("NoReadings", oldRoom.GetProperty("status").GetString());     // charged on the new room's bill
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var bill = await Data(response);
        Assert.Equal(100 * Electricity + 5 * Water, bill.GetProperty("totalAmount").GetDecimal());
        var lines = bill.GetProperty("lines").EnumerateArray().Select(l => l.GetProperty("description").GetString()!).ToList();
        Assert.Equal(4, lines.Count);
        Assert.Equal(2, lines.Count(l => l.Contains($"phòng {from.RoomCode} trước khi chuyển", StringComparison.Ordinal)));
        Assert.True(await factory.IsBilledAsync(start));       // the move-in base is locked without a line
    }

    // ------------------------------------------------------------------ UC-43 generate

    [Fact]
    public async Task GeneratingTheBillIssuesItLocksTheReadingsAndTellsTheResident()
    {
        var t = await factory.NewTenancyAsync();
        var (e, w) = await ReadBothAsync(t.RoomId);

        var response = await Bill(t.RoomId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var bill = await Data(response);
        var id = bill.GetProperty("id").GetGuid();
        Assert.Equal("Issued", bill.GetProperty("status").GetString());
        Assert.StartsWith($"HDDN-{Period.Replace("-", "", StringComparison.Ordinal)}-", bill.GetProperty("invoiceNo").GetString(), StringComparison.Ordinal);
        Assert.Equal(t.ResidentName, bill.GetProperty("residentName").GetString());
        var next = ThisMonth.AddMonths(1);
        Assert.Equal(new DateOnly(next.Year, next.Month, 5), DateOnly.Parse(bill.GetProperty("dueDate").GetString()!, CultureInfo.InvariantCulture));
        Assert.True(await factory.IsBilledAsync(e));
        Assert.True(await factory.IsBilledAsync(w));
        Assert.Equal(1, await factory.NotificationCountAsync(t.ResidentUserId, id));
        Assert.Equal(1, await factory.AuditCountAsync("GenerateUtilityBill", id));

        // BR-30: one bill per room and period; BR-27: a billed reading is locked.
        var again = await Bill(t.RoomId);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("MSG04", (await Error(again)).Code);
    }

    [Fact]
    public async Task GeneratingIsRefusedForAWrongPeriodRoomOrRole()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);
        var other = await factory.NewTenancyAsync(otherOwner: true);

        Assert.Equal(("MSG03", "periodMonth"), Strip(await Error(await Bill(t.RoomId, Month(1)))));
        Assert.Equal(("MSG03", "periodMonth"), Strip(await Error(await Bill(t.RoomId, "10/2026"))));
        Assert.Equal(("MSG02", "periodMonth"), Strip(await Error(await Send(HttpMethod.Post, "/api/v1/invoices", Owner, new { roomId = t.RoomId }))));
        Assert.Equal(("MSG02", "roomId"), Strip(await Error(await Send(HttpMethod.Post, "/api/v1/invoices", Owner, new { periodMonth = Period }))));
        Assert.Equal(HttpStatusCode.NotFound, (await Bill(other.RoomId)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Bill(t.RoomId, email: t.ResidentEmail)).StatusCode);
        Assert.Equal(0, await factory.InvoiceCountAsync(t.RoomId));

        static (string, string?) Strip((string Code, string? Field, string Message) e) => (e.Code, e.Field);
    }

    [Fact]
    public async Task TheWholePeriodIsBilledAtOnceAndOtherRoomsSayWhy()
    {
        var a = await factory.NewTenancyAsync();
        var b = await factory.NewTenancyAsync(houseId: a.HouseId);
        var c = await factory.NewTenancyAsync(houseId: a.HouseId);
        await ReadBothAsync(a.RoomId);
        await ReadBothAsync(b.RoomId);
        await factory.AddReadingAsync(c.RoomId, UtilityType.Electricity, Period, 0, 5);

        var response = await Send(HttpMethod.Post, "/api/v1/invoices/batch", Owner, new { periodMonth = Period, miniHouseId = a.HouseId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var data = await Data(response);
        Assert.Equal(2, data.GetProperty("created").GetArrayLength());
        var skipped = Assert.Single(data.GetProperty("skipped").EnumerateArray().ToList());
        Assert.Equal("MissingReading", skipped.GetProperty("status").GetString());
        Assert.Equal(c.RoomId, skipped.GetProperty("roomId").GetGuid());

        var nothing = await Send(HttpMethod.Post, "/api/v1/invoices/batch", Owner, new { periodMonth = Period, miniHouseId = a.HouseId });
        Assert.Equal(HttpStatusCode.Conflict, nothing.StatusCode);
        Assert.Equal("NOTHING_TO_BILL", (await Error(nothing)).Code);
    }

    // ------------------------------------------------------------------ UC-44 view

    [Fact]
    public async Task ResidentsSeeOnlyTheirOwnBillsWithTheLines()
    {
        var mine = await factory.NewTenancyAsync();
        var theirs = await factory.NewTenancyAsync(houseId: mine.HouseId);
        await ReadBothAsync(mine.RoomId);
        await ReadBothAsync(theirs.RoomId);
        var myBill = (await Data(await Bill(mine.RoomId))).GetProperty("id").GetGuid();
        var theirBill = (await Data(await Bill(theirs.RoomId))).GetProperty("id").GetGuid();

        var list = await Data(await Send(HttpMethod.Get, "/api/v1/invoices", mine.ResidentEmail));
        var detail = await Send(HttpMethod.Get, $"/api/v1/invoices/{myBill}", mine.ResidentEmail);
        var foreign = await Send(HttpMethod.Get, $"/api/v1/invoices/{theirBill}", mine.ResidentEmail);
        var owner = await Data(await Send(HttpMethod.Get, $"/api/v1/invoices?periodMonth={Period}&miniHouseId={mine.HouseId}", Owner));

        Assert.Equal([myBill], list.EnumerateArray().Select(i => i.GetProperty("id").GetGuid()));
        Assert.Equal(2, (await Data(detail)).GetProperty("lines").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(2, owner.GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound,
            (await Send(HttpMethod.Get, $"/api/v1/invoices/{myBill}", BillingApiFactory.OtherOwnerEmail)).StatusCode);
        Assert.Equal("MSG03", (await Error(await Send(HttpMethod.Get, "/api/v1/invoices?status=Draft2", Owner))).Code);
    }

    // ------------------------------------------------------------------ UC-39 / UC-40 rates

    [Fact]
    public async Task OwnerSetsTheRateOfEachMiniHouse()
    {
        var t = await factory.NewTenancyAsync(withRates: false);
        async Task<HttpResponseMessage> Put(object body, string email = Owner) => await Send(HttpMethod.Put, "/api/v1/tariffs", email, body);

        var set = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 3_800, effectiveFrom = Period });
        var next = await Put(new { miniHouseId = t.HouseId, utilityType = "electricity", unitPrice = 4_000, effectiveFrom = Month(1) });
        var corrected = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 4_100, effectiveFrom = Month(1) });

        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        var row = (await Data(corrected)).EnumerateArray()
            .Single(r => r.GetProperty("miniHouseId").GetGuid() == t.HouseId && r.GetProperty("utilityType").GetString() == "Electricity");
        Assert.Equal(3_800m, row.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(4_100m, row.GetProperty("upcomingPrice").GetDecimal());
        Assert.Equal(Month(1), row.GetProperty("upcomingFrom").GetString());
        var rates = await factory.RatesAsync(t.HouseId, UtilityType.Electricity);
        Assert.Equal(2, rates.Count);                                                  // corrected in place, not a third rate
        Assert.Equal(ThisMonth.AddMonths(1).AddDays(-1), rates[0].EffectiveTo);      // the previous rate ends the day before
        Assert.Equal(3, await factory.AuditCountAsync("ConfigureUtilityRate", t.HouseId));
        var water = (await Data(await Send(HttpMethod.Get, "/api/v1/tariffs", Owner))).EnumerateArray()
            .Single(r => r.GetProperty("miniHouseId").GetGuid() == t.HouseId && r.GetProperty("utilityType").GetString() == "Water");
        Assert.Equal(JsonValueKind.Null, water.GetProperty("currentPrice").ValueKind);
        Assert.Equal("m³", water.GetProperty("unit").GetString());
    }

    [Fact]
    public async Task ARateChosenForAFutureMonthByMistakeCanBeMovedBack()
    {
        var t = await factory.NewTenancyAsync(electricityFrom: ThisMonth);
        async Task<HttpResponseMessage> Put(object body) => await Send(HttpMethod.Put, "/api/v1/tariffs", Owner, body);

        var mistake = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 4_000, effectiveFrom = Month(10) });
        var later = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 4_000, effectiveFrom = Month(12) });
        var moved = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 4_000, effectiveFrom = Month(1) });

        Assert.Equal(HttpStatusCode.OK, mistake.StatusCode);
        Assert.Equal(HttpStatusCode.OK, later.StatusCode);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var rates = await factory.RatesAsync(t.HouseId, UtilityType.Electricity);
        Assert.Equal(2, rates.Count);
        Assert.Equal(ThisMonth.AddMonths(1), rates[1].EffectiveFrom);
        Assert.Null(rates[1].EffectiveTo);
        Assert.Equal(ThisMonth.AddMonths(1).AddDays(-1), rates[0].EffectiveTo);
        var row = (await Data(moved)).EnumerateArray()
            .Single(r => r.GetProperty("miniHouseId").GetGuid() == t.HouseId && r.GetProperty("utilityType").GetString() == "Electricity");
        Assert.Equal(Month(1), row.GetProperty("upcomingFrom").GetString());
    }

    [Fact]
    public async Task OnlyOneUpcomingRateIsKeptWhenTheMonthIsMovedLaterOrEarlier()
    {
        var t = await factory.NewTenancyAsync(electricityFrom: ThisMonth);
        async Task<HttpResponseMessage> Put(object body) => await Send(HttpMethod.Put, "/api/v1/tariffs", Owner, body);
        async Task<JsonElement> Water(HttpResponseMessage response) => (await Data(response)).EnumerateArray()
            .Single(r => r.GetProperty("miniHouseId").GetGuid() == t.HouseId && r.GetProperty("utilityType").GetString() == "Water");

        await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 16_000, effectiveFrom = Month(1) });
        var later = await Water(await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 16_000, effectiveFrom = Month(5) }));
        var earlier = await Water(await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 17_000, effectiveFrom = Month(3) }));

        Assert.Equal(Month(5), later.GetProperty("upcomingFrom").GetString());
        Assert.Equal(Month(3), earlier.GetProperty("upcomingFrom").GetString());
        Assert.Equal(17_000m, earlier.GetProperty("upcomingPrice").GetDecimal());
        var rates = await factory.RatesAsync(t.HouseId, UtilityType.Water);
        Assert.Equal(2, rates.Count);
        Assert.Equal(ThisMonth.AddMonths(3), rates[1].EffectiveFrom);
        Assert.Null(rates[1].EffectiveTo);
        Assert.Equal(ThisMonth.AddMonths(3).AddDays(-1), rates[0].EffectiveTo);
    }

    [Fact]
    public async Task TheCurrentMonthKeepsTheOldRateAndANewRateStartsNextMonth()
    {
        var t = await factory.NewTenancyAsync(electricityFrom: ThisMonth);
        async Task<HttpResponseMessage> Put(object body) => await Send(HttpMethod.Put, "/api/v1/tariffs", Owner, body);

        var thisMonth = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 3_600, effectiveFrom = Period });
        var nextMonth = await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 3_600, effectiveFrom = Month(1) });

        Assert.Equal(HttpStatusCode.BadRequest, thisMonth.StatusCode);
        Assert.Equal("effectiveFrom", (await Error(thisMonth)).Field);
        Assert.Equal(HttpStatusCode.OK, nextMonth.StatusCode);
        var rates = await factory.RatesAsync(t.HouseId, UtilityType.Electricity);
        Assert.Equal(2, rates.Count);
        Assert.Equal(ThisMonth, rates[0].EffectiveFrom);
        Assert.Equal(ThisMonth.AddMonths(1).AddDays(-1), rates[0].EffectiveTo);
        Assert.Equal(3_600m, rates[1].UnitPrice);
    }

    [Fact]
    public async Task AFirstRateMayStartThisMonthButNotEarlier()
    {
        var t = await factory.NewTenancyAsync(withRates: false);
        async Task<HttpResponseMessage> Put(object body) => await Send(HttpMethod.Put, "/api/v1/tariffs", Owner, body);

        var earlier = await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 15_000, effectiveFrom = Month(-1) });
        var first = await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 15_000, effectiveFrom = Period });

        Assert.Equal(HttpStatusCode.BadRequest, earlier.StatusCode);
        Assert.Equal("effectiveFrom", (await Error(earlier)).Field);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(ThisMonth, Assert.Single(await factory.RatesAsync(t.HouseId, UtilityType.Water)).EffectiveFrom);
    }

    [Fact]
    public async Task ARateThatHasStartedStillCannotBeMovedEarlier()
    {
        var t = await factory.NewTenancyAsync(electricityFrom: ThisMonth);
        await Send(HttpMethod.Put, "/api/v1/tariffs", Owner,
            new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 4_000, effectiveFrom = Month(2) });

        var response = await Send(HttpMethod.Put, "/api/v1/tariffs", Owner,
            new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 3_000, effectiveFrom = Month(-1) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("effectiveFrom", (await Error(response)).Field);
        Assert.Equal(2, (await factory.RatesAsync(t.HouseId, UtilityType.Electricity)).Count);
    }

    [Theory]
    [InlineData(null, "unitPrice", "MSG02")]
    [InlineData(0d, "unitPrice", "MSG03")]
    [InlineData(-3500d, "unitPrice", "MSG03")]
    [InlineData(35000d, "unitPrice", "MSG03")]           // an extra zero: above 20,000 đ/kWh
    [InlineData(3500.5, "unitPrice", "MSG03")]           // VND has no cents
    public async Task AnInvalidRateIsRefused(double? price, string field, string code)
    {
        var t = await factory.NewTenancyAsync();

        var response = await Send(HttpMethod.Put, "/api/v1/tariffs", Owner,
            new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = price, effectiveFrom = Period });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Error(response);
        Assert.Equal((code, field), (error.Code, error.Field));
    }

    [Fact]
    public async Task OtherInvalidRateChangesAreRefused()
    {
        var t = await factory.NewTenancyAsync(electricityFrom: ThisMonth);
        async Task<(HttpStatusCode, string?)> Put(object body, string email = Owner)
        {
            var response = await Send(HttpMethod.Put, "/api/v1/tariffs", email, body);
            var text = await response.Content.ReadAsStringAsync();
            var field = text.Length > 0 && JsonDocument.Parse(text).RootElement.TryGetProperty("field", out var f) ? f.GetString() : null;
            return (response.StatusCode, field);
        }

        // Before the rate in force: earlier periods may already be billed with it.
        Assert.Equal((HttpStatusCode.BadRequest, "effectiveFrom"),
            await Put(new { miniHouseId = t.HouseId, utilityType = "Electricity", unitPrice = 3_000, effectiveFrom = Month(-1) }));
        Assert.Equal((HttpStatusCode.BadRequest, "effectiveFrom"),
            await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 10_000, effectiveFrom = Month(13) }));
        Assert.Equal((HttpStatusCode.BadRequest, "utilityType"), await Put(new { miniHouseId = t.HouseId, utilityType = "Gas", unitPrice = 10_000 }));
        Assert.Equal((HttpStatusCode.BadRequest, "miniHouseId"), await Put(new { utilityType = "Water", unitPrice = 10_000 }));
        Assert.Equal((HttpStatusCode.BadRequest, "unitPrice"), await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 250_000 }));
        Assert.Equal(HttpStatusCode.NotFound,
            (await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 10_000 }, BillingApiFactory.OtherOwnerEmail)).Item1);
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(new { miniHouseId = t.HouseId, utilityType = "Water", unitPrice = 10_000 }, t.ResidentEmail)).Item1);
        Assert.Single(await factory.RatesAsync(t.HouseId, UtilityType.Electricity));
    }

    // ------------------------------------------------------------------ FE-23: the due charges the issued bill

    [Fact]
    public async Task TheMonthlyDueChargesRentPlusTheIssuedBill()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);
        var bill = await Data(await Bill(t.RoomId));

        var dues = await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId }));

        var due = Assert.Single(dues.GetProperty("created").EnumerateArray().ToList());
        Assert.Equal(Rent + bill.GetProperty("totalAmount").GetDecimal(), due.GetProperty("totalAmount").GetDecimal());
        var detail = await Data(await Send(HttpMethod.Get, $"/api/v1/dues/{due.GetProperty("id").GetGuid()}", t.ResidentEmail));
        Assert.Equal(2, detail.GetProperty("utilityLines").GetArrayLength());
    }

    [Fact]
    public async Task ABillIssuedAfterTheDueIsAddedToThatDue()
    {
        var t = await factory.NewTenancyAsync();
        var first = await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId }));
        var dueId = Assert.Single(first.GetProperty("created").EnumerateArray().ToList()).GetProperty("id").GetGuid();
        Assert.Contains("chưa phát hành hóa đơn điện nước", Assert.Single(first.GetProperty("warnings").EnumerateArray().ToList()).GetString(),
            StringComparison.Ordinal);

        await ReadBothAsync(t.RoomId);
        var bill = await Data(await Bill(t.RoomId));
        var second = await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId }));

        var updated = Assert.Single(second.GetProperty("updated").EnumerateArray().ToList());
        Assert.Equal(dueId, updated.GetProperty("id").GetGuid());
        Assert.Equal(Rent + bill.GetProperty("totalAmount").GetDecimal(), updated.GetProperty("totalAmount").GetDecimal());
        var third = await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId });
        Assert.Equal("DUES_ALREADY_GENERATED", (await Error(third)).Code);
    }

    [Fact]
    public async Task TheRentOfAMonthStartedMidwayIsChargedForTheDaysLived()
    {
        var month = ThisMonth.AddMonths(-1);
        var days = month.AddMonths(1).AddDays(-1).Day;
        var t = await factory.NewTenancyAsync(contractStart: month.AddDays(20));      // moved in on the 21st
        var lived = days - 20;
        var expected = decimal.Round(Rent * lived / days / 1_000m, 0, MidpointRounding.AwayFromZero) * 1_000m;

        var preview = Assert.Single((await Data(await Send(HttpMethod.Get, $"/api/v1/dues/preview?period={Month(-1)}&miniHouseId={t.HouseId}", Owner)))
            .EnumerateArray().ToList());
        var dues = await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Month(-1), miniHouseId = t.HouseId }));

        Assert.Equal(("Create", expected, lived, days), (preview.GetProperty("action").GetString(), preview.GetProperty("rentAmount").GetDecimal(),
            preview.GetProperty("rentDays").GetInt32(), preview.GetProperty("daysInPeriod").GetInt32()));
        var due = Assert.Single(dues.GetProperty("created").EnumerateArray().ToList());
        Assert.Equal(expected, due.GetProperty("rentAmount").GetDecimal());
        Assert.Equal((lived, days), (due.GetProperty("rentDays").GetInt32(), due.GetProperty("daysInPeriod").GetInt32()));
        Assert.Contains(dues.GetProperty("warnings").EnumerateArray(), w => w.GetString()!.Contains($"{lived}/{days} ngày", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ThePreviewShowsEachContractWithoutSavingAnything()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);
        var bill = await Data(await Bill(t.RoomId));

        var preview = Assert.Single((await Data(await Send(HttpMethod.Get, $"/api/v1/dues/preview?period={Period}&miniHouseId={t.HouseId}", Owner)))
            .EnumerateArray().ToList());

        Assert.Equal("Create", preview.GetProperty("action").GetString());
        Assert.Equal(Rent, preview.GetProperty("rentAmount").GetDecimal());
        Assert.Equal(bill.GetProperty("totalAmount").GetDecimal(), preview.GetProperty("utilityAmount").GetDecimal());
        Assert.Equal(bill.GetProperty("invoiceNo").GetString(), preview.GetProperty("invoiceNo").GetString());
        Assert.Equal(0, await factory.DueCountAsync(t.ContractId));
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, $"/api/v1/dues/preview?period={Period}", t.ResidentEmail)).StatusCode);
        Assert.Equal("MSG03", (await Error(await Send(HttpMethod.Get, $"/api/v1/dues/preview?period={Month(1)}", Owner))).Code);
    }

    [Fact]
    public async Task AWrongDueWithoutPaymentsCanBeRemovedAndGeneratedAgain()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);
        var billTotal = (await Data(await Bill(t.RoomId))).GetProperty("totalAmount").GetDecimal();
        var dueId = Assert.Single((await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId })))
            .GetProperty("created").EnumerateArray().ToList()).GetProperty("id").GetGuid();

        var noReason = await Send(HttpMethod.Delete, $"/api/v1/dues/{dueId}", Owner, new { reason = "" });
        var foreign = await Send(HttpMethod.Delete, $"/api/v1/dues/{dueId}", BillingApiFactory.OtherOwnerEmail, new { reason = "Tao nham ky" });
        var removed = await Send(HttpMethod.Delete, $"/api/v1/dues/{dueId}", Owner, new { reason = "Tao nham ky" });

        Assert.Equal("MSG02", (await Error(noReason)).Code);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        Assert.False(await factory.DueExistsAsync(dueId));
        Assert.Equal(1, await factory.AuditCountAsync("DeleteDue", dueId));
        // The bill is released: generating again charges it in the new due.
        var again = Assert.Single((await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId })))
            .GetProperty("created").EnumerateArray().ToList());
        Assert.Equal(Rent + billTotal, again.GetProperty("totalAmount").GetDecimal());
    }

    [Fact]
    public async Task ADueWithAPaymentCannotBeRemoved()
    {
        var t = await factory.NewTenancyAsync();
        var dueId = await factory.AddDueAsync(t.ContractId, Period, MonthlyDueStatus.Unpaid);
        Assert.Equal(HttpStatusCode.Created,
            (await Send(HttpMethod.Post, $"/api/v1/dues/{dueId}/payments", Owner, new { amount = 500_000, method = "Cash" })).StatusCode);

        var refused = await Send(HttpMethod.Delete, $"/api/v1/dues/{dueId}", Owner, new { reason = "Tao nham ky" });

        Assert.Equal("DUE_HAS_PAYMENTS", (await Error(refused)).Code);
        Assert.True(await factory.DueExistsAsync(dueId));
    }

    [Fact]
    public async Task AWrongBillIsCancelledItsReadingsUnlockedAndTheRoomBilledAgain()
    {
        var t = await factory.NewTenancyAsync();
        var (e, _) = await ReadBothAsync(t.RoomId);
        var billId = (await Data(await Bill(t.RoomId))).GetProperty("id").GetGuid();

        var voided = await Send(HttpMethod.Post, $"/api/v1/invoices/{billId}/void", Owner, new { reason = "Nhap nham chi so dien" });

        Assert.Equal(HttpStatusCode.OK, voided.StatusCode);
        Assert.Equal("Void", (await Data(voided)).GetProperty("status").GetString());
        Assert.False(await factory.IsBilledAsync(e));
        Assert.Equal(1, await factory.AuditCountAsync("VoidUtilityBill", billId));
        // The unlocked reading is corrected (FE-07/08), then a new bill is issued for the same room and period.
        await factory.SetCurrentIndexAsync(e, 1_120);
        var again = await Bill(t.RoomId);
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        Assert.Equal(120 * Electricity + 6 * Water, (await Data(again)).GetProperty("totalAmount").GetDecimal());
        Assert.Equal("BILL_NOT_ISSUED", (await Error(await Send(HttpMethod.Post, $"/api/v1/invoices/{billId}/void", Owner, new { reason = "Huy lan nua" }))).Code);
    }

    [Fact]
    public async Task ABillChargedByADueIsNotCancelledDirectly()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);
        var billId = (await Data(await Bill(t.RoomId))).GetProperty("id").GetGuid();
        await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId });

        var refused = await Send(HttpMethod.Post, $"/api/v1/invoices/{billId}/void", Owner, new { reason = "Nhap nham chi so" });
        var noReason = await Send(HttpMethod.Post, $"/api/v1/invoices/{billId}/void", Owner, new { reason = " " });

        Assert.Equal("BILL_IN_DUE", (await Error(refused)).Code);
        Assert.Equal("MSG02", (await Error(noReason)).Code);
        Assert.Equal("Issued", await factory.InvoiceStatusAsync(billId));
    }

    [Fact]
    public async Task TheDueMonitorMarksDuesOverdueWithoutAnyoneOpeningTheScreens()
    {
        var t = await factory.NewTenancyAsync();
        var dueId = await factory.AddDueAsync(t.ContractId, Month(-1), MonthlyDueStatus.Unpaid, dueInDays: -2);

        await factory.RunDueMonitorAsync();

        Assert.Equal(MonthlyDueStatus.Overdue, await factory.DueStatusAsync(dueId));
        Assert.Equal(1, await factory.NotificationCountAsync(t.ResidentUserId, dueId));
    }

    [Fact]
    public async Task APaidDueIsNotChangedByALateBill()
    {
        var t = await factory.NewTenancyAsync();
        var dueId = await factory.AddDueAsync(t.ContractId, Period, MonthlyDueStatus.Paid);
        await ReadBothAsync(t.RoomId);
        await Bill(t.RoomId);

        var refused = await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId });

        Assert.Equal("DUES_ALREADY_GENERATED", (await Error(refused)).Code);
        Assert.Equal(Rent, await factory.TotalOfAsync(dueId));
    }

    [Fact]
    public async Task PayingTheWholeDueMarksTheBillPaid()
    {
        var t = await factory.NewTenancyAsync();
        await ReadBothAsync(t.RoomId);
        var billId = (await Data(await Bill(t.RoomId))).GetProperty("id").GetGuid();
        var due = Assert.Single((await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", Owner, new { period = Period, miniHouseId = t.HouseId })))
            .GetProperty("created").EnumerateArray().ToList());
        var dueId = due.GetProperty("id").GetGuid();

        var part = await Send(HttpMethod.Post, $"/api/v1/dues/{dueId}/payments", Owner, new { amount = 1_000_000, method = "Cash" });
        Assert.Equal(HttpStatusCode.Created, part.StatusCode);
        Assert.Equal("Issued", await factory.InvoiceStatusAsync(billId));
        var rest = await Send(HttpMethod.Post, $"/api/v1/dues/{dueId}/payments", Owner,
            new { amount = due.GetProperty("totalAmount").GetDecimal() - 1_000_000, method = "Cash" });
        Assert.Equal(HttpStatusCode.Created, rest.StatusCode);
        Assert.Equal("Paid", await factory.InvoiceStatusAsync(billId));
    }
}

/// <summary>
/// Core API on an in-memory SQLite database. Each test creates its own Mini-House, rooms (with meters), residents,
/// stays and contracts (rent 3,000,000 VND, paid on the 5th) so bills and dues never mix.
/// </summary>
public sealed class BillingApiFactory : WebApplicationFactory<Program>
{
    public const string GatewaySecret = "test-gateway-secret";
    public const string OwnerEmail = "demo@smartliving.local";
    public const string OtherOwnerEmail = "owner2@billing.test";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly Dictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);
    private bool _seeded;
    private Guid _otherOwner;
    private int _count;

    public sealed record Tenancy(Guid HouseId, Guid RoomId, string RoomCode, Guid ContractId, Guid ResidentUserId, string ResidentEmail, string ResidentName);

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", GatewaySecret);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("Auth:RequestsPerMinutePerIp", "100000");
        builder.UseSetting("Gateway:RequireGateway", "true");
        builder.UseSetting("Gateway:SharedSecret", GatewaySecret);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<SmartLivingDbContext>>();
            services.AddDbContext<SmartLivingDbContext>(o => o.UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, BillingSqliteModelCustomizer>());
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage, MemoryFileStorage>();
        });
    }

    private async Task SeedAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_seeded)
            {
                return;
            }
            await WithDbAsync(async db =>
            {
                var other = new User(Guid.NewGuid(), OtherOwnerEmail, "Other Owner", null, UserRoles.Owner, DatabaseInitializer.DemoPasswordHash,
                    UserStatus.Active, DateTime.UtcNow);
                db.Users.Add(other);
                await db.SaveChangesAsync();
                _otherOwner = other.Id;
            });
            _seeded = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// A rented room (in a new Mini-House unless <paramref name="houseId"/> is given) with its resident living there as
    /// representative and an active contract. Rates (3,500 đ/kWh, 15,000 đ/m³) start six months ago unless
    /// <paramref name="withRates"/> is false; the electricity rate can start at <paramref name="electricityFrom"/>.
    /// </summary>
    public async Task<Tenancy> NewTenancyAsync(bool withRates = true, Guid? houseId = null, bool occupied = true, bool otherOwner = false,
        DateOnly? electricityFrom = null, DateOnly? contractStart = null)
    {
        await SeedAsync();
        var n = Interlocked.Increment(ref _count);
        var now = DateTime.UtcNow;
        var today = VietnamTime.DateOf(now);
        var owner = otherOwner ? _otherOwner : DatabaseInitializer.DemoIds.Owner;
        var house = houseId ?? Guid.NewGuid();
        var code = string.Create(CultureInfo.InvariantCulture, $"P{n:000}");
        var room = MeteredRoom(house, code, RoomStatus.Occupied, now);
        var email = $"tenant{n}@billing.test";
        var name = $"Tenant {n}";
        var user = new User(Guid.NewGuid(), email, name, null, UserRoles.Resident, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, now);
        var resident = new Resident(Guid.NewGuid(), owner, user.Id, name, string.Create(CultureInfo.InvariantCulture, $"0930{n:00000000}"),
            null, email, null, now);
        var contract = new RentalContract(Guid.NewGuid(), $"HD-BL-{n:000}", house, room.Id, resident.Id, contractStart ?? today.AddMonths(-6), today.AddMonths(6),
            3_000_000, 6_000_000, 5, owner, now, status: ContractStatus.Active);
        await WithDbAsync(async db =>
        {
            if (houseId is null)
            {
                db.MiniHouses.Add(new MiniHouse(house, owner, $"House {n:000}", "1 Test Street", null, null, "Can Tho", null, null, now));
                if (withRates)
                {
                    var from = new DateOnly(today.Year, today.Month, 1).AddMonths(-6);
                    db.UtilityTariffs.AddRange(
                        new UtilityTariff(Guid.NewGuid(), house, UtilityType.Electricity, 3_500m, "kWh", electricityFrom ?? from, owner, now),
                        new UtilityTariff(Guid.NewGuid(), house, UtilityType.Water, 15_000m, "m3", from, owner, now));
                }
            }
            db.Rooms.Add(room);
            db.Users.Add(user);
            db.Residents.Add(resident);
            if (occupied)
            {
                db.Contracts.Add(contract);
                var stay = new Occupancy(Guid.NewGuid(), room.Id, resident.Id, today.AddMonths(-6), true, now);
                stay.CheckIn(today.AddMonths(-6), now);
                db.Occupancies.Add(stay);
            }
            await db.SaveChangesAsync();
        });
        return new Tenancy(house, room.Id, code, contract.Id, user.Id, email, name);
    }

    /// <summary>A resident who moved this month from one room to another of the same Mini-House (UC-42).</summary>
    public async Task<(Tenancy From, Tenancy To)> NewTransferAsync()
    {
        var to = await NewTenancyAsync();
        var n = Interlocked.Increment(ref _count);
        var now = DateTime.UtcNow;
        var today = VietnamTime.DateOf(now);
        var moved = new DateOnly(today.Year, today.Month, 1);
        var code = string.Create(CultureInfo.InvariantCulture, $"P{n:000}");
        var fromRoom = MeteredRoom(to.HouseId, code, RoomStatus.Vacant, now);
        await WithDbAsync(async db =>
        {
            db.Rooms.Add(fromRoom);
            var resident = await db.Residents.SingleAsync(r => r.UserId == to.ResidentUserId);
            var newStay = await db.Occupancies.SingleAsync(o => o.ResidentId == resident.Id);
            var oldStay = new Occupancy(Guid.NewGuid(), fromRoom.Id, resident.Id, today.AddMonths(-8), true, null, null, OccupancyStatus.Active, now);
            oldStay.MarkTransferred(moved, now);
            db.Occupancies.Add(oldStay);
            await db.SaveChangesAsync();
            db.Entry(newStay).Property(o => o.TransferredFromId).CurrentValue = oldStay.Id;
            await db.SaveChangesAsync();
        });
        return (to with { RoomId = fromRoom.Id, RoomCode = code }, to);
    }

    private static Room MeteredRoom(Guid houseId, string code, string status, DateTime now)
    {
        var room = new Room(Guid.NewGuid(), houseId, code, 1, 20, 3_000_000, 2, now);
        room.UpdateDetails(code, 1, 20, 3_000_000, 2, $"E-{code}", $"W-{code}", null, status, now);
        return room;
    }

    public async Task AddRateAsync(Guid houseId, string type, decimal price, DateOnly from) =>
        await WithDbAsync(async db =>
        {
            db.UtilityTariffs.Add(new UtilityTariff(Guid.NewGuid(), houseId, type, price, type == UtilityType.Water ? "m3" : "kWh", from,
                DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow));
            await db.SaveChangesAsync();
        });

    public async Task<Guid> AddReadingAsync(Guid roomId, string type, string period, decimal previous, decimal current,
        string kind = ReadingKind.Periodic)
    {
        var id = Guid.NewGuid();
        await WithDbAsync(async db =>
        {
            db.Add(new MeterReading(id, roomId, type, period, kind, previous, current, DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow));
            await db.SaveChangesAsync();
        });
        await Task.Delay(5);     // distinct RecordedAt keeps the meter order of same-period readings deterministic
        return id;
    }

    /// <summary>A rent-only due of the period with the given status (paid in full when Paid).</summary>
    public async Task<Guid> AddDueAsync(Guid contractId, string period, string status, int dueInDays = 10)
    {
        var id = Guid.NewGuid();
        await WithDbAsync(async db =>
        {
            var now = DateTime.UtcNow;
            var due = new MonthlyDue(id, contractId, null, period, 3_000_000m, 0, 0, VietnamTime.DateOf(now).AddDays(dueInDays), now);
            db.MonthlyDues.Add(due);
            db.Entry(due).Property(d => d.Status).CurrentValue = status;
            if (status == MonthlyDueStatus.Paid)
            {
                db.Entry(due).Property(d => d.PaidAmount).CurrentValue = due.TotalAmount;
            }
            await db.SaveChangesAsync();
        });
        return id;
    }

    /// <summary>Stands for a correction made in FE-07 / FE-08 (only possible once the reading is unlocked).</summary>
    public async Task SetCurrentIndexAsync(Guid readingId, decimal current) =>
        await WithDbAsync(async db =>
        {
            var reading = await db.MeterReadings.SingleAsync(m => m.Id == readingId);
            Assert.False(reading.IsBilled);
            db.Entry(reading).Property(m => m.CurrentIndex).CurrentValue = current;
            await db.SaveChangesAsync();
        });

    public Task<bool> IsBilledAsync(Guid readingId) =>
        QueryAsync(db => db.MeterReadings.AsNoTracking().Where(m => m.Id == readingId).Select(m => m.IsBilled).SingleAsync());

    public Task<int> InvoiceCountAsync(Guid roomId) => QueryAsync(db => db.Invoices.AsNoTracking().CountAsync(i => i.RoomId == roomId));

    public Task<int> DueCountAsync(Guid contractId) => QueryAsync(db => db.MonthlyDues.AsNoTracking().CountAsync(d => d.ContractId == contractId));

    public Task<bool> DueExistsAsync(Guid dueId) => QueryAsync(db => db.MonthlyDues.AsNoTracking().AnyAsync(d => d.Id == dueId));

    public Task<string> DueStatusAsync(Guid dueId) =>
        QueryAsync(db => db.MonthlyDues.AsNoTracking().Where(d => d.Id == dueId).Select(d => d.Status).SingleAsync());

    /// <summary>One pass of the due monitor job, as the host runs it every hour.</summary>
    public Task RunDueMonitorAsync() =>
        Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<SmartLiving.Api.Features.Payments.DueMonitorJob>().Single()
            .RunOnceAsync(CancellationToken.None);

    public Task<string> InvoiceStatusAsync(Guid invoiceId) =>
        QueryAsync(db => db.Invoices.AsNoTracking().Where(i => i.Id == invoiceId).Select(i => i.Status).SingleAsync());

    public Task<decimal> TotalOfAsync(Guid dueId) =>
        QueryAsync(db => db.MonthlyDues.AsNoTracking().Where(d => d.Id == dueId).Select(d => d.TotalAmount).SingleAsync());

    public Task<List<UtilityTariff>> RatesAsync(Guid houseId, string type) =>
        QueryAsync(async db => (await db.UtilityTariffs.AsNoTracking().Where(t => t.MiniHouseId == houseId && t.UtilityType == type).ToListAsync())
            .OrderBy(t => t.EffectiveFrom).ToList());

    public Task<int> AuditCountAsync(string action, Guid entityId) =>
        QueryAsync(db => db.AuditLogs.AsNoTracking().CountAsync(a => a.Action == action && a.EntityId == entityId.ToString()));

    public Task<int> NotificationCountAsync(Guid userId, Guid referenceId) =>
        QueryAsync(db => db.Notifications.AsNoTracking().CountAsync(n => n.UserId == userId && n.ReferenceId == referenceId));

    /// <summary>Access token of <paramref name="email"/> (cached; every account uses the demo password).</summary>
    public async Task<string> TokenAsync(HttpClient client, string email)
    {
        await SeedAsync();
        if (_tokens.TryGetValue(email, out var cached))
        {
            return cached;
        }
        var response = await client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative),
            new { email, password = DatabaseInitializer.DemoPassword });
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("accessToken").GetString()!;
        _tokens[email] = token;
        return token;
    }

    private async Task WithDbAsync(Func<SmartLivingDbContext, Task> work)
    {
        using var scope = Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private async Task<T> QueryAsync<T>(Func<SmartLivingDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            _lock.Dispose();
        }
    }
}

/// <summary>
/// SQLite stand-in for SQL Server: concurrency tokens are not generated, and meter indexes are stored as numbers so the
/// CHECK constraint comparing them (current ≥ previous) works (SQLite would compare decimals as text).
/// </summary>
public sealed class BillingSqliteModelCustomizer(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties())
                     .Where(p => p.IsConcurrencyToken && p.ValueGenerated == Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate))
        {
            property.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
        }
        modelBuilder.Entity<MeterReading>(e =>
        {
            e.Property(m => m.PreviousIndex).HasConversion<double>();
            e.Property(m => m.CurrentIndex).HasConversion<double>();
        });
    }
}
