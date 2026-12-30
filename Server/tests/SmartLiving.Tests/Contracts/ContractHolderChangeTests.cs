using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.Contracts;

/// <summary>
/// FE-22: the contract goes on under another person of the room when its holder leaves suddenly or hands it over
/// (BR-19, BR-47, BR-48). Every day is charged once and earlier debts stay with the old holder.
/// </summary>
public sealed class ContractHolderChangeTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    /// <summary>The first day of last month; contracts of these tests started five months before it.</summary>
    private static readonly DateOnly LastMonth = new DateOnly(Today.Year, Today.Month, 1).AddMonths(-1);
    private static readonly DateOnly Start = LastMonth.AddMonths(-5);
    private static readonly DateOnly End = LastMonth.AddMonths(8).AddDays(-1);
    private static readonly DateOnly LeftOn = LastMonth.AddDays(19);

    private readonly HttpClient _client = factory.CreateClient();

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task Refused(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal((status, code), (response.StatusCode, (await Body(response)).GetProperty("code").GetString()));
        response.Dispose();
    }

    private static async Task<JsonElement> Done(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await Body(response)).GetProperty("data");
    }

    private async Task<string> Login(string email = "demo@smartliving.local") =>
        (await Done(await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword }))).GetProperty("accessToken").GetString()!;

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private sealed record Setup(Guid Room, Guid Contract, Person Holder, Person Roommate);
    private sealed record Person(Guid Id, string Email, Guid? Stay);

    /// <summary>A room whose contract is held by one person, with a roommate living there; each has an app account.</summary>
    private Task<Setup> Room(bool holderMovedIn = true, bool roommate = true, DateOnly? end = null) => Db(async db =>
    {
        var owner = DatabaseInitializer.DemoIds.Owner;
        var house = new MiniHouse(Guid.NewGuid(), owner, $"Nhà trọ {Guid.NewGuid():N}", "Test address", null, null, null, null, null, DateTime.UtcNow);
        var room = new Room(Guid.NewGuid(), house.Id, "K1", 1, 20m, 3_000_000m, 4, DateTime.UtcNow);
        db.AddRange(house, room);
        Person Add(bool living, bool representative, DateOnly since)
        {
            var user = new User(Guid.NewGuid(), $"{Guid.NewGuid():N}@example.com", "Người dùng", null, UserRoles.Resident,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow);
            var resident = new Resident(Guid.NewGuid(), owner, user.Id, $"Cư dân {user.Id:N}", user.Id.ToString("N")[..12], "0901234567", null, null, DateTime.UtcNow);
            db.AddRange(user, resident);
            if (!living) return new Person(resident.Id, user.Email, null);
            var stay = new Occupancy(Guid.NewGuid(), room.Id, resident.Id, since, representative, null, null, OccupancyStatus.Active, DateTime.UtcNow);
            db.Add(stay);
            return new Person(resident.Id, user.Email, stay.Id);
        }
        var holder = Add(holderMovedIn, true, Start);
        var other = Add(roommate, !holderMovedIn, Start.AddDays(10));
        var contract = new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], house.Id, room.Id, holder.Id, Start, end ?? End,
            3_000_000m, 2_000_000m, 5, owner, DateTime.UtcNow, "Không nuôi thú cưng.", status: ContractStatus.Active);
        db.Add(contract);
        await db.SaveChangesAsync();
        return new Setup(room.Id, contract.Id, holder, other);
    });

    private Task<int> Bill(Guid contract, DateOnly month, decimal paid = 0) => Db(async db =>
    {
        var due = new MonthlyDue(Guid.NewGuid(), contract, null, month.ToString("yyyy-MM", CultureInfo.InvariantCulture), 3_000_000m, 0m, 0m, month.AddMonths(1).AddDays(4), DateTime.UtcNow);
        db.Add(due);
        return await db.SaveChangesAsync();
    });

    private Task<HttpResponseMessage> Leave(string token, Person person, DateOnly on) =>
        _client.Post($"/api/v1/occupancies/{person.Stay}/check-out", new { checkOutDate = Iso(on) }, token);

    private Task<HttpResponseMessage> Change(string token, Guid contract, Guid resident, string? reason = "Người đứng tên rời đi đột ngột") =>
        _client.Post($"/api/v1/contracts/{contract}/holder-change", new { residentId = resident, reason }, token);

    private async Task<JsonElement> Contract(string token, Guid id) => await Done(await _client.Get($"/api/v1/contracts/{id}", token));

    /// <summary>Days of rent each contract would be charged for the month, by contract number.</summary>
    private async Task<int> RentDays(string token, DateOnly month, string contractNo) =>
        (await Done(await _client.Get($"/api/v1/dues/preview?period={month:yyyy-MM}", token))).EnumerateArray()
            .Where(p => p.GetProperty("contractNo").GetString() == contractNo).Sum(p => p.GetProperty("rentDays").GetInt32());

    private async Task<List<string>> Events(string token, Guid resident) =>
        (await Done(await _client.Get($"/api/v1/residents/{resident}", token))).GetProperty("events").EnumerateArray().Select(e => e.GetProperty("action").GetString()!).ToList();

    private Task<List<string>> Told(string email) => Db(db =>
        (from n in db.Notifications join u in db.Users on n.UserId equals u.Id where u.Email == email select n.Title).ToListAsync());

    private static string No(JsonElement contract) => contract.GetProperty("contractNo").GetString()!;

    [Fact]
    public async Task ARoommateTakesTheContractOverAfterTheHolderLeftSuddenly()
    {
        var token = await Login();
        var s = await Room();
        Assert.False((await Contract(token, s.Contract)).GetProperty("holderLeft").GetBoolean());
        await Done(await Leave(token, s.Holder, LeftOn));
        Assert.True((await Contract(token, s.Contract)).GetProperty("holderLeft").GetBoolean());

        var preview = await Done(await _client.Get($"/api/v1/contracts/{s.Contract}/holder-change", token));
        Assert.Equal((Iso(LeftOn), Iso(LeftOn.AddDays(1))), (preview.GetProperty("holderLeftOn").GetString(), preview.GetProperty("startDate").GetString()));
        Assert.Equal(s.Roommate.Id, Assert.Single(preview.GetProperty("candidates").EnumerateArray()).GetProperty("residentId").GetGuid());

        var taken = await Done(await Change(token, s.Contract, s.Roommate.Id));
        Assert.Equal(("Active", Iso(LeftOn.AddDays(1)), Iso(End)),
            (taken.GetProperty("status").GetString(), taken.GetProperty("startDate").GetString(), taken.GetProperty("endDate").GetString()));
        Assert.Equal((3_000_000m, 2_000_000m, "Không nuôi thú cưng."),
            (taken.GetProperty("monthlyRent").GetDecimal(), taken.GetProperty("depositAmount").GetDecimal(), taken.GetProperty("terms").GetString()));
        var old = await Contract(token, s.Contract);
        Assert.Equal("Terminated", old.GetProperty("status").GetString());
        Assert.False(taken.GetProperty("holderLeft").GetBoolean());

        // The month is split on the day the holder left: nothing is charged twice, nothing is missed.
        var days = LastMonth.AddMonths(1).AddDays(-1).Day;
        Assert.Equal(20, await RentDays(token, LastMonth, No(old)));
        Assert.Equal(days - 20, await RentDays(token, LastMonth, No(taken)));

        var history = await Done(await _client.Get($"/api/v1/contracts/{s.Contract}/history", token));
        Assert.Equal("CONTRACT_HOLDER_CHANGED", history.EnumerateArray().Last().GetProperty("action").GetString());
        Assert.Contains("RESIDENT_CONTRACT_HANDED_OVER", await Events(token, s.Holder.Id));
        Assert.Contains("RESIDENT_CONTRACT_TAKEN_OVER", await Events(token, s.Roommate.Id));
        Assert.Contains("Hợp đồng thuê đã đổi người đứng tên", await Told(s.Holder.Email));
        Assert.Contains("Bạn đứng tên hợp đồng phòng K1", await Told(s.Roommate.Email));
    }

    [Fact]
    public async Task TheHolderCanHandItOverWhileStillLivingThere()
    {
        var token = await Login();
        var s = await Room();
        var taken = await Done(await Change(token, s.Contract, s.Roommate.Id, "Chuyển cho bạn cùng phòng"));
        Assert.Equal(Iso(Today.AddDays(1)), taken.GetProperty("startDate").GetString());

        var old = No(await Contract(token, s.Contract));
        var month = new DateOnly(Today.Year, Today.Month, 1);
        Assert.Equal(Today.Day, await RentDays(token, month, old));
        Assert.Equal(month.AddMonths(1).AddDays(-1).Day - Today.Day, await RentDays(token, month, No(taken)));

        // Nobody had to move out, and the former holder can now leave without a contract to settle.
        var departure = await Done(await _client.Get($"/api/v1/occupancies/{s.Holder.Stay}/departure", token));
        Assert.Equal(JsonValueKind.Null, departure.GetProperty("heldContract").ValueKind);
    }

    [Fact]
    public async Task AMonthAlreadyBilledIsNotChargedToTheNewHolder()
    {
        var token = await Login();
        var s = await Room();
        await Bill(s.Contract, LastMonth);
        await Done(await Leave(token, s.Holder, LeftOn));

        var preview = await Done(await _client.Get($"/api/v1/contracts/{s.Contract}/holder-change", token));
        Assert.Equal((1, 3_000_000m, Iso(LastMonth.AddMonths(1).AddDays(-1))),
            (preview.GetProperty("unpaidCount").GetInt32(), preview.GetProperty("unpaidAmount").GetDecimal(), preview.GetProperty("billedUntil").GetString()));

        var taken = await Done(await Change(token, s.Contract, s.Roommate.Id));
        Assert.Equal(Iso(LastMonth.AddMonths(1)), taken.GetProperty("startDate").GetString());
        Assert.Equal(0, await RentDays(token, LastMonth, No(taken)));
        // The debt stays where it was.
        Assert.Equal(s.Contract, await Db(async db => (await db.MonthlyDues.SingleAsync(d => d.ContractId == s.Contract)).ContractId));
    }

    [Fact]
    public async Task AnEarlyRenewalIsHandedOverWithBothOfItsTerms()
    {
        var token = await Login();
        var s = await Room();
        var renewed = await Done(await _client.Post($"/api/v1/contracts/{s.Contract}/renew", new { newEndDate = Iso(End.AddYears(1)), monthlyRent = 3_300_000m }, token));
        var renewal = renewed.GetProperty("id").GetGuid();

        var taken = await Done(await Change(token, renewal, s.Roommate.Id));
        Assert.Equal((Iso(End.AddDays(1)), Iso(End.AddYears(1)), 3_300_000m),
            (taken.GetProperty("startDate").GetString(), taken.GetProperty("endDate").GetString(), taken.GetProperty("monthlyRent").GetDecimal()));
        var now = await Contract(token, taken.GetProperty("renewedFromId").GetGuid());
        Assert.Equal(("Renewed", Iso(Today.AddDays(1)), Iso(End), 3_000_000m),
            (now.GetProperty("status").GetString(), now.GetProperty("startDate").GetString(), now.GetProperty("endDate").GetString(), now.GetProperty("monthlyRent").GetDecimal()));
        Assert.NotEqual(No(now), No(taken));
        foreach (var old in new[] { s.Contract, renewal })
        {
            Assert.Equal("Terminated", (await Contract(token, old)).GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task AHolderWhoNeverCameLeavesTheRentToThoseWhoDid()
    {
        var token = await Login();
        var s = await Room(holderMovedIn: false);
        // Signed and still expected: not reported as gone.
        Assert.False((await Contract(token, s.Contract)).GetProperty("holderLeft").GetBoolean());
        var taken = await Done(await Change(token, s.Contract, s.Roommate.Id, "Người ký không đến ở"));
        Assert.Equal(Iso(Start.AddDays(10)), taken.GetProperty("startDate").GetString());
    }

    [Fact]
    public async Task ANewcomerCanMoveInOnceTheContractWasHandedOver()
    {
        var token = await Login();
        var s = await Room();
        await Done(await Leave(token, s.Holder, LeftOn));
        var newcomer = await Db(async db =>
        {
            var resident = new Resident(Guid.NewGuid(), DatabaseInitializer.DemoIds.Owner, null, "Người mới", Guid.NewGuid().ToString("N")[..12], "0901234567", null, null, DateTime.UtcNow);
            var stay = new Occupancy(Guid.NewGuid(), s.Room, resident.Id, Today, false, null, null, OccupancyStatus.Assigned, DateTime.UtcNow);
            db.AddRange(resident, stay);
            await db.SaveChangesAsync();
            return stay.Id;
        });
        Task<HttpResponseMessage> CheckIn() => _client.Post($"/api/v1/occupancies/{newcomer}/check-in", new { checkInDate = Iso(Today) }, token);
        await Refused(await CheckIn(), HttpStatusCode.Conflict, "CONTRACT_HOLDER_LEFT");
        // This month is billed to the old holder, so the new contract starts next month; the room is let all the same.
        await Bill(s.Contract, new DateOnly(Today.Year, Today.Month, 1));
        var taken = await Done(await Change(token, s.Contract, s.Roommate.Id));
        Assert.Equal(Iso(new DateOnly(Today.Year, Today.Month, 1).AddMonths(1)), taken.GetProperty("startDate").GetString());
        await Done(await CheckIn());
    }

    [Fact]
    public async Task OnlySomeoneOfTheRoomTakesOverAnActiveContractWithAReason()
    {
        var token = await Login();
        var s = await Room();
        var elsewhere = await Room();
        await Refused(await Change(token, s.Contract, elsewhere.Roommate.Id), HttpStatusCode.Conflict, "HOLDER_NOT_IN_ROOM");
        await Refused(await Change(token, s.Contract, s.Holder.Id), HttpStatusCode.BadRequest, "MSG03");
        await Refused(await Change(token, s.Contract, s.Roommate.Id, "  "), HttpStatusCode.BadRequest, "MSG02");
        await Refused(await Change(token, s.Contract, Guid.NewGuid()), HttpStatusCode.NotFound, "NOT_FOUND");
        await Refused(await Change(await Login("resident@smartliving.local"), s.Contract, s.Roommate.Id), HttpStatusCode.Forbidden, "MSG10");

        var ending = await Room(end: Today.AddDays(1));
        await Refused(await Change(token, ending.Contract, ending.Roommate.Id), HttpStatusCode.Conflict, "CONTRACT_TERM_TOO_SHORT");
        await Done(await Change(token, s.Contract, s.Roommate.Id));
        await Refused(await Change(token, s.Contract, s.Roommate.Id), HttpStatusCode.Conflict, "CONTRACT_NOT_ACTIVE");
    }

    [Fact]
    public async Task AnotherOwnerCannotReachTheChange()
    {
        var s = await Room();
        var email = $"{Guid.NewGuid():N}@example.com";
        await Db(async db =>
        {
            db.Users.Add(new User(Guid.NewGuid(), email, "Chủ trọ khác", null, UserRoles.Owner, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });
        var other = await Login(email);
        await Refused(await _client.Get($"/api/v1/contracts/{s.Contract}/holder-change", other), HttpStatusCode.Forbidden, "CONTRACT_ACCESS_DENIED");
        await Refused(await Change(other, s.Contract, s.Roommate.Id), HttpStatusCode.Forbidden, "CONTRACT_ACCESS_DENIED");
    }

    [Fact]
    public async Task TheUtilityBillOfTheMonthIsChargedOnceToTheOneWhoStays()
    {
        var token = await Login();
        var s = await Room();
        await Done(await Leave(token, s.Holder, LeftOn));
        var taken = await Done(await Change(token, s.Contract, s.Roommate.Id));
        await Db(async db =>
        {
            var bill = new Invoice(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], s.Room, s.Roommate.Stay,
                LastMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture), Today, DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow);
            bill.Issue(400_000m, DateTime.UtcNow);
            db.Add(bill);
            return await db.SaveChangesAsync();
        });
        var rows = (await Done(await _client.Get($"/api/v1/dues/preview?period={LastMonth:yyyy-MM}", token))).EnumerateArray()
            .ToDictionary(p => p.GetProperty("contractNo").GetString()!, p => p.GetProperty("utilityAmount").GetDecimal());
        Assert.Equal((400_000m, 0m), (rows[No(taken)], rows[No(await Contract(token, s.Contract))]));
    }
}
