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

/// <summary>FE-22 create, activate (deposit), renew, terminate and history of rental contracts (UC-102 … UC-106).</summary>
public sealed class ContractApiTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");
    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    private async Task<string> Login(string email = "demo@smartliving.local")
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private Task<Guid> Room(Guid? ownerId = null) => Db(async db =>
    {
        var now = DateTime.UtcNow;
        var houseId = Guid.NewGuid();
        db.MiniHouses.Add(new MiniHouse(houseId, ownerId ?? DatabaseInitializer.DemoIds.Owner, $"Nhà trọ {houseId:N}",
            "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ", null, null, now));
        var room = new Room(Guid.NewGuid(), houseId, "A101", 1, 20m, 3_000_000m, 2, now);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room.Id;
    });

    private Task<Guid> Resident(Guid? ownerId = null, Guid? userId = null) => Db(async db =>
    {
        var id = Guid.NewGuid();
        db.Residents.Add(new Resident(id, ownerId ?? DatabaseInitializer.DemoIds.Owner, userId, $"Cư dân {id:N}",
            id.ToString("N")[..12], "0901234567", null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return id;
    });

    private Task<HttpResponseMessage> Create(string token, Guid roomId, Guid residentId, string start = "2026-10-01",
        string end = "2027-09-30", decimal rent = 3_500_000m, int dueDay = 5) =>
        _client.Post("/api/v1/contracts", new { roomId, residentId, startDate = start, endDate = end, monthlyRent = rent,
            depositAmount = rent, paymentDueDay = dueDay, terms = "Không nuôi thú cưng." }, token);

    private async Task<Guid> NewContract(string token, Guid roomId, Guid residentId, bool activate = false)
    {
        using var created = await Create(token, roomId, residentId);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await Data(created)).GetProperty("id").GetGuid();
        if (activate)
        {
            Assert.Equal(HttpStatusCode.OK, (await Activate(token, id)).StatusCode);
        }
        return id;
    }

    private Task<HttpResponseMessage> Activate(string token, Guid id, string method = "BankTransfer") =>
        _client.Post($"/api/v1/contracts/{id}/activate",
            new { depositAmount = 3_500_000m, depositReceivedOn = "2026-09-28", paymentMethod = method, note = "Đã ký hợp đồng" }, token);

    private Task<HttpResponseMessage> Renew(string token, Guid id, string newEnd = "2028-09-30") =>
        _client.Post($"/api/v1/contracts/{id}/renew", new { newEndDate = newEnd, monthlyRent = 3_800_000m }, token);

    private Task<HttpResponseMessage> Terminate(string token, Guid id, string? reason = "Cư dân chuyển đi") =>
        _client.Post($"/api/v1/contracts/{id}/terminate", new { reason }, token);

    private async Task<string[]> HistoryActions(string token, Guid id) =>
        (await Data(await _client.Get($"/api/v1/contracts/{id}/history", token))).EnumerateArray()
            .Select(h => h.GetProperty("action").GetString()!).ToArray();

    [Fact]
    public async Task ContractGoesFromDraftToActiveToRenewedWithHistory()
    {
        var token = await Login();
        var room = await Room();
        var resident = await Resident();

        using var created = await Create(token, room, resident);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = await Data(created);
        var id = draft.GetProperty("id").GetGuid();
        Assert.Equal("Draft", draft.GetProperty("status").GetString());
        Assert.Matches(@"^HD-\d{4}-\d{4}$", draft.GetProperty("contractNo").GetString());
        Assert.Equal("A101", draft.GetProperty("roomCode").GetString());

        using var activated = await Activate(token, id);
        Assert.Equal(HttpStatusCode.OK, activated.StatusCode);
        Assert.Equal("Active", (await Data(activated)).GetProperty("status").GetString());

        using var renewed = await Renew(token, id);
        Assert.Equal(HttpStatusCode.Created, renewed.StatusCode);
        var successor = await Data(renewed);
        Assert.Equal("Active", successor.GetProperty("status").GetString());
        Assert.Equal(id, successor.GetProperty("renewedFromId").GetGuid());
        Assert.Equal("2027-10-01", successor.GetProperty("startDate").GetString());
        Assert.Equal("2028-09-30", successor.GetProperty("endDate").GetString());
        Assert.Equal(3_800_000m, successor.GetProperty("monthlyRent").GetDecimal());
        Assert.Equal("Không nuôi thú cưng.", successor.GetProperty("terms").GetString());

        var old = await Data(await _client.Get($"/api/v1/contracts/{id}", token));
        Assert.Equal("Renewed", old.GetProperty("status").GetString());
        Assert.Equal(["CONTRACT_CREATED", "CONTRACT_ACTIVATED", "CONTRACT_RENEWED"], await HistoryActions(token, id));

        var history = await Data(await _client.Get($"/api/v1/contracts/{id}/history", token));
        Assert.Equal("Nhận cọc 3.500.000đ ngày 28/09/2026 bằng chuyển khoản. Đã ký hợp đồng", history[1].GetProperty("detail").GetString());
    }

    /// <summary>An Active contract stored directly, so its dates can lie in the past.</summary>
    private Task<Guid> ActiveContract(Guid roomId, Guid residentId, DateOnly start, DateOnly end) => Db(async db =>
    {
        var room = await db.Rooms.AsNoTracking().SingleAsync(r => r.Id == roomId);
        var contract = new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], room.MiniHouseId, roomId, residentId,
            start, end, 3_100_000m, 3_000_000m, 5, DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow, status: ContractStatus.Active);
        db.Add(contract);
        await db.SaveChangesAsync();
        return contract.Id;
    });

    [Fact]
    public async Task TerminationRecordsTheDepositSettlement()
    {
        var token = await Login();
        var id = await NewContract(token, await Room(), await Resident(), activate: true);

        using var tooMuch = await _client.Post($"/api/v1/contracts/{id}/terminate",
            new { reason = "Trả phòng", depositRefunded = 3_000_000m, depositDeducted = 600_000m, settlementNote = "Hư khoá" }, token);
        Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode);
        using var noReason = await _client.Post($"/api/v1/contracts/{id}/terminate",
            new { reason = "Trả phòng", depositRefunded = 3_000_000m, depositDeducted = 500_000m }, token);
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        using var ended = await _client.Post($"/api/v1/contracts/{id}/terminate",
            new { reason = "Trả phòng", depositRefunded = 3_000_000m, depositDeducted = 500_000m, settlementNote = "Thay ổ khoá" }, token);
        Assert.Equal(HttpStatusCode.OK, ended.StatusCode);
        var history = await Data(await _client.Get($"/api/v1/contracts/{id}/history", token));
        Assert.Equal("Trả phòng. Quyết toán cọc: hoàn 3.000.000đ, khấu trừ 500.000đ (Thay ổ khoá)",
            history.EnumerateArray().Last().GetProperty("detail").GetString());
    }

    [Fact]
    public async Task TheLastMonthIsStillBilledAfterTheContractEnds()
    {
        var token = await Login();
        var room = await Room();
        var resident = await Resident();
        var id = await ActiveContract(room, resident, new DateOnly(2026, 9, 1), new DateOnly(2027, 8, 31));
        await Db(async db =>
        {
            var stay = new Occupancy(Guid.NewGuid(), room, resident, new DateOnly(2026, 9, 1), true, null, null, OccupancyStatus.Active, DateTime.UtcNow);
            stay.CheckOut(new DateOnly(2026, 10, 20), DateTime.UtcNow);
            db.Add(stay);
            return await db.SaveChangesAsync();
        });
        Assert.Equal(HttpStatusCode.OK, (await Terminate(token, id)).StatusCode);
        var contractNo = (await Data(await _client.Get($"/api/v1/contracts/{id}", token))).GetProperty("contractNo").GetString();

        // October was not billed before check-out: it can still be, for the days the contract was in force.
        var october = await Data(await _client.Get("/api/v1/dues/preview?period=2026-10", token));
        var last = Assert.Single(october.EnumerateArray(), p => p.GetProperty("contractNo").GetString() == contractNo);
        Assert.Equal(20, last.GetProperty("rentDays").GetInt32());
        // Terminated today, but the tenant left on 20/10: November is not charged.
        var november = await Data(await _client.Get("/api/v1/dues/preview?period=2026-11", token));
        Assert.DoesNotContain(november.EnumerateArray(), p => p.GetProperty("contractNo").GetString() == contractNo);
    }

    [Fact]
    public async Task ContractsPastTheirEndExpireAndOnesEndingSoonAreRemindedOnce()
    {
        var token = await Login();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pastRoom = await Room();
        var past = await ActiveContract(pastRoom, await Resident(), today.AddYears(-1), today.AddDays(-2));
        var soon = await ActiveContract(await Room(), await Resident(), today.AddMonths(-6), today.AddDays(10));
        var later = await ActiveContract(await Room(), await Resident(), today.AddMonths(-1), today.AddMonths(6));

        await RunLifecycle();
        await RunLifecycle();

        Assert.Equal("Expired", (await Data(await _client.Get($"/api/v1/contracts/{past}", token))).GetProperty("status").GetString());
        Assert.Contains("CONTRACT_EXPIRED", await HistoryActions(token, past));
        Assert.Equal("Active", (await Data(await _client.Get($"/api/v1/contracts/{soon}", token))).GetProperty("status").GetString());
        Assert.Single(await HistoryActions(token, soon), a => a == "CONTRACT_EXPIRY_REMINDED");
        Assert.Empty(await HistoryActions(token, later));

        // The room is free for a new contract again, and the expired one can still be renewed while the tenant stays.
        using var renewed = await Renew(token, past, today.AddYears(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(HttpStatusCode.Created, renewed.StatusCode);
        Assert.Equal(today.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), (await Data(renewed)).GetProperty("startDate").GetString());
    }

    private async Task RunLifecycle()
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SmartLiving.Api.Features.Contracts.ContractLifecycleService>()
            .RunAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ActivationNotifiesAResidentWithAnAppAccount()
    {
        var token = await Login();
        var resident = await Resident(userId: DatabaseInitializer.DemoIds.Resident);
        var id = await NewContract(token, await Room(), resident, activate: true);

        var notified = await Db(db => db.Set<AppNotification>().AnyAsync(n =>
            n.UserId == DatabaseInitializer.DemoIds.Resident && n.ReferenceId == id));
        Assert.True(notified);
    }

    [Theory]
    [InlineData("2026-10-01", "2026-10-01", 3_000_000, 5, "endDate")]
    [InlineData("2026-10-01", "2027-09-30", 0, 5, "monthlyRent")]
    [InlineData("2026-10-01", "2027-09-30", 3_000_000, 29, "paymentDueDay")]
    public async Task InvalidTermsAreRejectedWithTheField(string start, string end, int rent, int dueDay, string field)
    {
        var token = await Login();
        using var response = await Create(token, await Room(), await Resident(), start, end, rent, dueDay);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(field, (await Body(response)).GetProperty("field").GetString());
    }

    [Fact]
    public async Task RoomHoldsOneActiveContractAtATime()
    {
        var token = await Login();
        var room = await Room();
        await NewContract(token, room, await Resident(), activate: true);

        using var overlapping = await Create(token, room, await Resident(), "2027-01-01", "2027-12-31");
        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);
        Assert.Equal("CONTRACT_OVERLAP", await Code(overlapping));

        // A draft for the next period may be prepared, but it cannot take effect while the current one is Active.
        using var nextDraft = await Create(token, room, await Resident(), "2027-10-01", "2028-09-30");
        Assert.Equal(HttpStatusCode.Created, nextDraft.StatusCode);
        using var activateNext = await Activate(token, (await Data(nextDraft)).GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, activateNext.StatusCode);
        Assert.Equal("CONTRACT_OVERLAP", await Code(activateNext));
    }

    [Fact]
    public async Task StatusRulesAreEnforced()
    {
        var token = await Login();
        var draft = await NewContract(token, await Room(), await Resident());

        using var renewDraft = await Renew(token, draft);
        Assert.Equal(HttpStatusCode.Conflict, renewDraft.StatusCode);
        Assert.Equal("CONTRACT_NOT_ACTIVE", await Code(renewDraft));

        Assert.Equal(HttpStatusCode.OK, (await Activate(token, draft)).StatusCode);
        using var again = await Activate(token, draft);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("CONTRACT_NOT_DRAFT", await Code(again));

        using var badMethod = await Activate(token, await NewContract(token, await Room(), await Resident()), "Bitcoin");
        Assert.Equal(HttpStatusCode.BadRequest, badMethod.StatusCode);

        using var noReason = await Terminate(token, draft, "  ");
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal("MSG02", await Code(noReason));

        using var terminated = await Terminate(token, draft);
        Assert.Equal(HttpStatusCode.OK, terminated.StatusCode);
        var data = await Data(terminated);
        Assert.Equal("Terminated", data.GetProperty("status").GetString());
        Assert.Equal("Cư dân chuyển đi", data.GetProperty("terminationReason").GetString());

        using var twice = await Terminate(token, draft);
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        Assert.Equal("CONTRACT_NOT_TERMINABLE", await Code(twice));
    }

    [Fact]
    public async Task TerminationWaitsForCheckOutAndCheckInNeedsTheContract()
    {
        var token = await Login();
        var room = await Room();
        var resident = await Resident();
        var contract = await NewContract(token, room, resident, activate: true);

        using var assigned = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = room, residentId = resident, checkInDate = "2026-10-01", isRepresentative = true }, token);
        var occupancy = (await Data(assigned)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/occupancies/{occupancy}/check-in", new { checkInDate = "2026-10-01" }, token)).StatusCode);

        using var blocked = await Terminate(token, contract);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("OCCUPANCY_STILL_ACTIVE", await Code(blocked));

        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/occupancies/{occupancy}/check-out", new { checkOutDate = "2026-12-31" }, token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Terminate(token, contract)).StatusCode);
        Assert.Equal(["CONTRACT_CREATED", "CONTRACT_ACTIVATED", "CONTRACT_TERMINATED"], await HistoryActions(token, contract));
    }

    [Fact]
    public async Task OwnersSeeAndManageOnlyTheirOwnContracts()
    {
        var token = await Login();
        var otherEmail = $"{Guid.NewGuid():N}@example.com";
        var otherOwner = await Db(async db =>
        {
            var id = Guid.NewGuid();
            db.Users.Add(new User(id, otherEmail, "Chủ trọ khác", null, UserRoles.Owner, DatabaseInitializer.DemoPasswordHash,
                UserStatus.Active, DateTime.UtcNow));
            await db.SaveChangesAsync();
            return id;
        });
        var otherRoom = await Room(otherOwner);
        var otherResident = await Resident(otherOwner);
        var theirs = await NewContract(await Login(otherEmail), otherRoom, otherResident);

        Assert.Equal(HttpStatusCode.Forbidden, (await Create(token, otherRoom, await Resident())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(token, await Room(), otherResident)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/contracts/{theirs}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/contracts/{theirs}/history", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Activate(token, theirs)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Terminate(token, theirs)).StatusCode);

        var mine = await Data(await _client.Get("/api/v1/contracts", token));
        Assert.DoesNotContain(mine.EnumerateArray(), c => c.GetProperty("id").GetGuid() == theirs);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/contracts/{Guid.NewGuid()}", token)).StatusCode);
    }

    [Fact]
    public async Task ListFiltersByStatusAndSearch()
    {
        var token = await Login();
        var room = await Room();
        var active = await NewContract(token, room, await Resident(), activate: true);
        var no = (await Data(await _client.Get($"/api/v1/contracts/{active}", token))).GetProperty("contractNo").GetString();

        var byNumber = await Data(await _client.Get($"/api/v1/contracts?search={no}", token));
        Assert.Equal(active, Assert.Single(byNumber.EnumerateArray()).GetProperty("id").GetGuid());

        var drafts = await Data(await _client.Get($"/api/v1/contracts?roomId={room}&status=Draft", token));
        Assert.Empty(drafts.EnumerateArray());
    }

    [Theory]
    [InlineData("admin@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    public async Task OnlyOwnersUseContractRoutes(string email)
    {
        var token = await Login(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/contracts", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(token, Guid.NewGuid(), Guid.NewGuid())).StatusCode);
    }

    [Fact]
    public async Task ARoomWithPeopleIsContractedToOneOfThem()
    {
        var token = await Login();
        var room = await Room();
        var living = await Resident();
        var outsider = await Resident();
        // Drafted while the room was still empty: allowed, anyone may be about to move in.
        var early = await NewContract(token, room, outsider);
        await Db(async db =>
        {
            db.Set<Occupancy>().Add(new Occupancy(Guid.NewGuid(), room, living, new DateOnly(2026, 10, 1), true, null, null,
                OccupancyStatus.Assigned, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });

        using var forOutsider = await Create(token, room, outsider);
        Assert.Equal(HttpStatusCode.Conflict, forOutsider.StatusCode);
        Assert.Equal("HOLDER_NOT_IN_ROOM", await Code(forOutsider));
        using var activateEarly = await Activate(token, early);
        Assert.Equal("HOLDER_NOT_IN_ROOM", await Code(activateEarly));

        var theirs = await NewContract(token, room, living, activate: true);
        // The holder leaves for good: the contract can be ended but not renewed in their name.
        await Db(async db =>
        {
            var resident = await db.Set<Resident>().FindAsync(living);
            resident!.Deactivate(DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });
        using var renewed = await Renew(token, theirs);
        Assert.Equal(HttpStatusCode.Conflict, renewed.StatusCode);
        Assert.Equal("RESIDENT_INACTIVE", await Code(renewed));
    }

    [Fact]
    public async Task ARenewalMadeEarlyKeepsTheRoomUnderContractUntilTheOldEndDate()
    {
        var token = await Login();
        var room = await Room();
        var holder = await Resident();
        var roommate = await Resident();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var current = await ActiveContract(room, holder, today.AddMonths(-1), today.AddMonths(6));
        using var renewed = await Renew(token, current, today.AddMonths(18).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(HttpStatusCode.Created, renewed.StatusCode);
        var successor = (await Data(renewed)).GetProperty("id").GetGuid();

        // Still in force today: a roommate can move in and no second contract can claim the same days.
        var stay = await Db(async db =>
        {
            var o = new Occupancy(Guid.NewGuid(), room, roommate, today, false, null, null, OccupancyStatus.Assigned, DateTime.UtcNow);
            db.Set<Occupancy>().Add(o);
            await db.SaveChangesAsync();
            return o.Id;
        });
        using var checkIn = await _client.Post($"/api/v1/occupancies/{stay}/check-in", new { checkInDate = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) }, token);
        Assert.Equal(HttpStatusCode.OK, checkIn.StatusCode);
        using var overlapping = await Create(token, room, roommate, today.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            today.AddMonths(2).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("CONTRACT_OVERLAP", await Code(overlapping));

        // Ending the renewal ends the tenancy, not only next year's part of it.
        using var checkOut = await _client.Post($"/api/v1/occupancies/{stay}/check-out", new { }, token);
        Assert.Equal(HttpStatusCode.OK, checkOut.StatusCode);
        using var ended = await Terminate(token, successor);
        Assert.Equal(HttpStatusCode.OK, ended.StatusCode);
        Assert.Equal("Terminated", (await Data(await _client.Get($"/api/v1/contracts/{current}", token))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task AnonymousRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/contracts")).StatusCode);
}
