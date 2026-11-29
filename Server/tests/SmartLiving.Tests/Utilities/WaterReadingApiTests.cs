using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Constants;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Billing;
using Xunit;

namespace SmartLiving.Tests.Utilities;

public sealed class WaterReadingApiTests(BillingApiFactory factory) : IClassFixture<BillingApiFactory>
{
    private const string Water = "/api/v1/utility/readings/water";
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

    private Task<HttpResponseMessage> Record(Guid room, decimal previous = 10, decimal current = 14, string? period = null, string path = Water) =>
        Send(HttpMethod.Post, path, new { roomId = room, periodMonth = period ?? Period, previousIndex = previous, currentIndex = current, note = "Đồng hồ nước" });

    private async Task<Guid> TransferredStayAsync(Guid roomId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var stay = await db.Occupancies.SingleAsync(o => o.RoomId == roomId);
        var source = await db.Occupancies.SingleAsync(o => o.Id == stay.TransferredFromId);
        stay.CheckIn(source.CheckOutDate!.Value, DateTime.UtcNow);
        await db.SaveChangesAsync();
        return stay.Id;
    }

    [Fact]
    public async Task OwnerRecordsViewsAndCorrectsAWaterReading()
    {
        var t = await factory.NewTenancyAsync();

        var created = await Data(await Record(t.RoomId));
        var id = created.GetProperty("id").GetGuid();
        var history = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings?roomId={t.RoomId}"));
        var corrected = await Data(await Send(HttpMethod.Put, $"{Water}/{id}",
            new { roomId = t.RoomId, periodMonth = Period, previousIndex = 10, currentIndex = 16, note = "Đã đối chiếu" }));

        Assert.Equal("Water", created.GetProperty("utilityType").GetString());
        Assert.Equal(4, created.GetProperty("consumption").GetDecimal());
        Assert.Contains(history.EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
        Assert.Equal(6, corrected.GetProperty("consumption").GetDecimal());
        Assert.Equal("Đã đối chiếu", corrected.GetProperty("note").GetString());
    }

    [Fact]
    public async Task OnlyTheOwnerOfTheRoomCanWriteWaterReadings()
    {
        var other = await factory.NewTenancyAsync(otherOwner: true);
        var mine = await factory.NewTenancyAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await Record(other.RoomId)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, Water,
            new { roomId = mine.RoomId, periodMonth = Period, previousIndex = 0, currentIndex = 1 }, mine.ResidentEmail)).StatusCode);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(20, 19)]
    [InlineData(0, 1.234)]
    [InlineData(0, 10000000000)]
    public async Task InvalidIndicesAreRejected(decimal previous, decimal current)
    {
        var t = await factory.NewTenancyAsync();

        var response = await Record(t.RoomId, previous, current);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WaterHasItsOwnIndexChainSeparateFromElectricity()
    {
        var t = await factory.NewTenancyAsync();

        await Data(await Record(t.RoomId, 100, 150, PreviousPeriod, "/api/v1/utility/readings/electricity"));
        await Data(await Record(t.RoomId, 10, 14, PreviousPeriod));

        Assert.Equal(HttpStatusCode.Conflict, (await Record(t.RoomId, 10, 14, PreviousPeriod)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Record(t.RoomId, 13, 18)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Record(t.RoomId, 14, 18, "2099-01")).StatusCode);
        await Data(await Record(t.RoomId, 14, 18));
    }

    [Fact]
    public async Task AnElectricityReadingCannotBeEditedAsWater()
    {
        var t = await factory.NewTenancyAsync();
        var power = await Data(await Record(t.RoomId, 100, 150, path: "/api/v1/utility/readings/electricity"));

        var response = await Send(HttpMethod.Put, $"{Water}/{power.GetProperty("id").GetGuid()}",
            new { roomId = t.RoomId, periodMonth = Period, previousIndex = 100, currentIndex = 160 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WaterIsBilledAtTheWaterRateAndLockedUntilTheBillIsVoided()
    {
        var t = await factory.NewTenancyAsync();
        await Data(await Record(t.RoomId, 100, 150, path: "/api/v1/utility/readings/electricity"));
        var id = (await Data(await Record(t.RoomId, 10, 14))).GetProperty("id").GetGuid();

        var preview = await Data(await Send(HttpMethod.Get, $"/api/v1/invoices/charges?periodMonth={Period}&roomId={t.RoomId}"));
        var bill = await Data(await Send(HttpMethod.Post, "/api/v1/invoices", new { roomId = t.RoomId, periodMonth = Period }));
        var input = new { roomId = t.RoomId, periodMonth = Period, previousIndex = 10, currentIndex = 15 };
        var locked = await Send(HttpMethod.Put, $"{Water}/{id}", input);
        await Data(await Send(HttpMethod.Post, $"/api/v1/invoices/{bill.GetProperty("id").GetGuid()}/void", new { reason = "Đối chiếu chỉ số nước" }));
        var unlocked = await Send(HttpMethod.Put, $"{Water}/{id}", input);

        Assert.Equal(50 * 3_500 + 4 * 15_000, preview[0].GetProperty("totalAmount").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
    }

    [Fact]
    public async Task ATransferStoresTheClosingAndStartingWaterIndexesTogether()
    {
        var (from, to) = await factory.NewTransferAsync();
        var destination = await TransferredStayAsync(to.RoomId);
        var input = new { destinationOccupancyId = destination, sourcePreviousIndex = 10, sourceClosingIndex = 13, destinationStartingIndex = 40 };

        var result = await Data(await Send(HttpMethod.Post, $"{Water}/transfers", input));
        var again = await Send(HttpMethod.Post, $"{Water}/transfers", input);
        var next = await Record(to.RoomId, 40, 45);
        var oldRoom = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings?roomId={from.RoomId}&periodMonth={Period}"));

        Assert.Equal(2, result.GetArrayLength());
        Assert.All(result.EnumerateArray(), r => Assert.Equal("Water", r.GetProperty("utilityType").GetString()));
        Assert.Equal("Closing", result[0].GetProperty("readingKind").GetString());
        Assert.Equal(3, result[0].GetProperty("consumption").GetDecimal());
        Assert.Equal(0, result[1].GetProperty("consumption").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        Assert.Single(oldRoom.EnumerateArray());
    }

    [Fact]
    public async Task AFailedTransferSavesNothing()
    {
        var (from, to) = await factory.NewTransferAsync();
        var destination = await TransferredStayAsync(to.RoomId);

        var response = await Send(HttpMethod.Post, $"{Water}/transfers",
            new { destinationOccupancyId = destination, sourcePreviousIndex = 10, sourceClosingIndex = 13, destinationStartingIndex = -1 });
        var rows = await Data(await Send(HttpMethod.Get, $"/api/v1/utility/readings?roomId={from.RoomId}"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(rows.EnumerateArray());
    }

    [Fact]
    public async Task TheResidentSeesTheWaterUsageOfTheirRoom()
    {
        var t = await factory.NewTenancyAsync();
        await Data(await Record(t.RoomId, 10, 14));

        var mine = await Data(await Send(HttpMethod.Get, "/api/v1/me/utilities", email: t.ResidentEmail));

        Assert.Contains(mine.GetProperty("readings").EnumerateArray(),
            r => r.GetProperty("utilityType").GetString() == "Water" && r.GetProperty("consumption").GetDecimal() == 4);
    }
}
