using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Occupancies;

/// <summary>
/// FE-06: sudden changes in a room (UC-25 … UC-30, BR-17 … BR-24). An occupied room always has a representative who
/// lives there, people move in under a contract of someone of the room, and every change is kept in the history.
/// </summary>
public sealed class RoomRepresentativeAndDepartureTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");

    private static async Task Refused(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal((status, code), (response.StatusCode, (await Body(response)).GetProperty("code").GetString()));
        response.Dispose();
    }

    private static async Task<JsonElement> Done(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await Data(response);
    }

    private async Task<string> Login(string email = "demo@smartliving.local") =>
        (await Done(await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword }))).GetProperty("accessToken").GetString()!;

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private Task<Guid[]> Rooms(int count) => Db(async db =>
    {
        var house = new MiniHouse(Guid.NewGuid(), DatabaseInitializer.DemoIds.Owner, $"Nhà trọ {Guid.NewGuid():N}", "Test address",
            null, null, null, null, null, DateTime.UtcNow);
        var rooms = Enumerable.Range(1, count).Select(i => new Room(Guid.NewGuid(), house.Id, $"P{i}", 1, 20m, 3_000_000m, 4, DateTime.UtcNow)).ToList();
        db.Add(house);
        db.AddRange(rooms);
        await db.SaveChangesAsync();
        return rooms.Select(r => r.Id).ToArray();
    });

    /// <summary>A resident with an app account, so the notifications can be read.</summary>
    private Task<(Guid Id, string Email)> Resident() => Db(async db =>
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new User(Guid.NewGuid(), email, "Người dùng", null, UserRoles.Resident, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow);
        var id = Guid.NewGuid();
        db.Add(user);
        db.Residents.Add(new Resident(id, DatabaseInitializer.DemoIds.Owner, user.Id, $"Cư dân {id:N}", id.ToString("N")[..12], "0901234567", null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (id, email);
    });

    private Task<Guid> Contract(Guid roomId, Guid residentId, string status = ContractStatus.Active) => Db(async db =>
    {
        var room = await db.Rooms.AsNoTracking().SingleAsync(r => r.Id == roomId);
        var contract = new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], room.MiniHouseId, roomId, residentId,
            new DateOnly(2026, 9, 1), new DateOnly(2027, 8, 31), 3_000_000m, 3_000_000m, 5, DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow, status: status);
        db.Add(contract);
        await db.SaveChangesAsync();
        return contract.Id;
    });

    private async Task<Guid> Assign(string token, Guid room, Guid resident, bool representative = false, string checkIn = "2026-10-01") =>
        (await Done(await _client.Post("/api/v1/occupancies/assign",
            new { roomId = room, residentId = resident, checkInDate = checkIn, isRepresentative = representative }, token))).GetProperty("id").GetGuid();

    private Task<HttpResponseMessage> CheckIn(string token, Guid stay, string date = "2026-10-01") =>
        _client.Post($"/api/v1/occupancies/{stay}/check-in", new { checkInDate = date }, token);

    private Task<HttpResponseMessage> CheckOut(string token, Guid stay, object? body = null) =>
        _client.Post($"/api/v1/occupancies/{stay}/check-out", body ?? new { checkOutDate = "2026-11-20" }, token);

    private Task<HttpResponseMessage> Represent(string token, Guid stay, bool value = true) =>
        _client.Post($"/api/v1/occupancies/{stay}/representative", new { isRepresentative = value }, token);

    private async Task<HttpResponseMessage> Cancel(string token, Guid stay)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/occupancies/{stay}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    /// <summary>Moves a new resident in; the first one holds the room's contract.</summary>
    private async Task<(Guid Stay, Guid Resident, string Email)> Living(string token, Guid room, string checkIn = "2026-10-01")
    {
        var (resident, email) = await Resident();
        var stay = await Assign(token, room, resident);
        if (!await Db(db => db.Contracts.AnyAsync(c => c.RoomId == room)))
        {
            await Contract(room, resident);
        }
        await Done(await CheckIn(token, stay, checkIn));
        return (stay, resident, email);
    }

    private async Task<bool> Represents(string token, Guid stay) =>
        (await Done(await _client.Get($"/api/v1/occupancies/{stay}", token))).GetProperty("isRepresentative").GetBoolean();

    private Task<string> RoomState(Guid room) => Db(async db => (await db.Rooms.AsNoTracking().SingleAsync(r => r.Id == room)).Status);

    private async Task<List<string>> Events(string token, Guid resident) =>
        (await Done(await _client.Get($"/api/v1/residents/{resident}", token))).GetProperty("events").EnumerateArray()
            .Select(e => e.GetProperty("action").GetString()!.Replace("RESIDENT_", "")).Reverse().ToList();

    private Task<List<string>> Told(string email) => Db(db =>
        (from n in db.Notifications join u in db.Users on n.UserId equals u.Id where u.Email == email select n.Title).ToListAsync());

    [Fact]
    public async Task TheFirstPersonOfARoomRepresentsItWithoutBeingAsked()
    {
        var token = await Login();
        var rooms = await Rooms(2);
        var first = await Living(token, rooms[0]);
        var second = await Living(token, rooms[0]);
        Assert.True(await Represents(token, first.Stay));
        Assert.False(await Represents(token, second.Stay));

        // The same when someone is transferred into an empty room.
        await Contract(rooms[1], second.Resident);
        var moved = await Done(await _client.Post($"/api/v1/occupancies/{second.Stay}/transfer", new { newRoomId = rooms[1], transferDate = "2026-11-01" }, token));
        Assert.True(moved.GetProperty("isRepresentative").GetBoolean());
        Assert.Contains("Bạn là người đại diện phòng P2", await Told(second.Email));
    }

    [Fact]
    public async Task WhoeverMovesInFirstTakesOverFromARepresentativeStillOnTheWay()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var (late, lateEmail) = await Resident();
        var lateStay = await Assign(token, room, late, representative: true);
        await Contract(room, late);
        var early = await Living(token, room);

        Assert.True(await Represents(token, early.Stay));
        Assert.False(await Represents(token, lateStay));
        Assert.Contains("Thay đổi người đại diện phòng P1", await Told(lateEmail));
        await Refused(await Represent(token, lateStay), HttpStatusCode.Conflict, "REPRESENTATIVE_NOT_LIVING");
    }

    [Fact]
    public async Task TheRoleIsHandedOverButNeverDropped()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var first = await Living(token, room);
        await Refused(await Represent(token, first.Stay, false), HttpStatusCode.Conflict, "REPRESENTATIVE_REQUIRED");
        Assert.True(await Represents(token, first.Stay));

        var second = await Living(token, room);
        await Done(await Represent(token, first.Stay, false));
        Assert.False(await Represents(token, first.Stay));
        Assert.True(await Represents(token, second.Stay));
    }

    [Fact]
    public async Task TheOwnerCanChooseWhoTakesOverWhenTheRepresentativeLeaves()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var leaving = await Living(token, room);
        var longest = await Living(token, room);
        var chosen = await Living(token, room, "2026-10-10");
        var waiting = await Assign(token, room, (await Resident()).Id);

        foreach (var wrong in new[] { leaving.Stay, waiting, Guid.NewGuid() })
        {
            await Refused(await CheckOut(token, leaving.Stay, new { checkOutDate = "2026-11-20", nextRepresentativeOccupancyId = wrong }),
                HttpStatusCode.BadRequest, "INVALID_REPRESENTATIVE");
        }
        await Done(await CheckOut(token, leaving.Stay, new { checkOutDate = "2026-11-20", nextRepresentativeOccupancyId = chosen.Stay }));
        Assert.True(await Represents(token, chosen.Stay));
        Assert.False(await Represents(token, longest.Stay));
    }

    [Fact]
    public async Task TheDepartureCheckTellsWhatTheOwnerStillHasToSettle()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var leaving = await Living(token, room);
        var first = await Living(token, room);
        var second = await Living(token, room, "2026-10-10");
        await Db(async db =>
        {
            var contract = await db.Contracts.SingleAsync(c => c.RoomId == room);
            db.Add(new MonthlyDue(Guid.NewGuid(), contract.Id, null, "2026-10", 3_000_000m, 0m, 0m, new DateOnly(2026, 10, 5), DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });

        var check = await Done(await _client.Get($"/api/v1/occupancies/{leaving.Stay}/departure", token));
        Assert.True(check.GetProperty("isRepresentative").GetBoolean());
        Assert.Equal([first.Stay, second.Stay], check.GetProperty("successors").EnumerateArray().Select(s => s.GetProperty("occupancyId").GetGuid()));
        Assert.Equal(2, check.GetProperty("stayingCount").GetInt32());
        Assert.StartsWith("T-", check.GetProperty("heldContract").GetProperty("contractNo").GetString());
        Assert.Equal((1, 3_000_000m), (check.GetProperty("unpaidCount").GetInt32(), check.GetProperty("unpaidAmount").GetDecimal()));

        var roommate = await Done(await _client.Get($"/api/v1/occupancies/{first.Stay}/departure", token));
        Assert.False(roommate.GetProperty("isRepresentative").GetBoolean());
        Assert.Equal(JsonValueKind.Null, roommate.GetProperty("heldContract").ValueKind);
        Assert.Equal(0, roommate.GetProperty("unpaidCount").GetInt32());
    }

    [Fact]
    public async Task RepairCostsOfAnyoneWhoLeavesAreShownUntilCollected()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var holder = await Living(token, room);
        var roommate = await Living(token, room);
        Task<int> Repair(Guid resident, decimal share, bool collected = false, Guid? chargedTo = null) => Db(async db =>
        {
            var request = new MaintenanceRequest(Guid.NewGuid(), $"YC-T-{Guid.NewGuid():N}"[..20], room, resident,
                "Plumbing", "Vòi nước hỏng", "Vòi nước bồn rửa bị gãy", "Medium", null, DateTime.UtcNow);
            var cost = new MaintenanceAssessment(Guid.NewGuid(), request.Id, CostParty.Resident, share, 0m, share, null, DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow);
            cost.ChargeTo(chargedTo);
            if (collected) cost.SettleShare(true, null, DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow);
            db.AddRange(request, cost);
            return await db.SaveChangesAsync();
        });
        async Task<decimal> Pending(Guid stay) =>
            (await Done(await _client.Get($"/api/v1/occupancies/{stay}/departure", token))).GetProperty("pendingRepairAmount").GetDecimal();

        // On no contract: the owner collects it from the person who reported it, and is reminded here.
        await Repair(roommate.Resident, 120_000m);
        await Repair(roommate.Resident, 80_000m, collected: true);
        Assert.Equal((0m, 120_000m), (await Pending(holder.Stay), await Pending(roommate.Stay)));

        // Reported by the roommate but agreed by the room head: the contract holder owes it, not the roommate.
        var contract = await Db(db => db.Contracts.Where(c => c.RoomId == room).Select(c => c.Id).SingleAsync());
        await Repair(roommate.Resident, 50_000m, chargedTo: contract);
        Assert.Equal((50_000m, 120_000m), (await Pending(holder.Stay), await Pending(roommate.Stay)));
    }

    [Fact]
    public async Task SomeoneWhoNeverMovedInIsCancelledNotCheckedOut()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var (resident, email) = await Resident();
        var stay = await Assign(token, room, resident);
        await Refused(await CheckOut(token, stay), HttpStatusCode.Conflict, "OCCUPANCY_NOT_CHECKED_IN");

        // BR-17: an open contract is ended first, here as when the resident is removed.
        var contract = await Contract(room, resident, ContractStatus.Draft);
        await Refused(await Cancel(token, stay), HttpStatusCode.Conflict, "RESIDENT_HAS_CONTRACT");
        await Done(await _client.Post($"/api/v1/contracts/{contract}/terminate", new { reason = "Không đến ở" }, token));

        using var cancelled = await Cancel(token, stay);
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        Assert.Equal("ASSIGNMENT_CANCELLED", (await Events(token, resident)).First(e => e.StartsWith("ASSIGNMENT", StringComparison.Ordinal)));
        Assert.Contains("Đã huỷ xếp phòng P1", await Told(email));
    }

    [Fact]
    public async Task OnlyWhatHappenedIsRecordedAndStaysNeverOverlap()
    {
        var token = await Login();
        var rooms = await Rooms(2);
        var tomorrow = DateTime.UtcNow.AddHours(7).AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var living = await Living(token, rooms[0]);
        await Contract(rooms[1], living.Resident);
        var waiting = await Assign(token, rooms[0], (await Resident()).Id, checkIn: tomorrow);

        await Refused(await CheckIn(token, waiting, tomorrow), HttpStatusCode.BadRequest, "DATE_IN_FUTURE");
        await Refused(await CheckOut(token, living.Stay, new { checkOutDate = tomorrow }), HttpStatusCode.BadRequest, "DATE_IN_FUTURE");
        await Refused(await _client.Post($"/api/v1/occupancies/{living.Stay}/transfer", new { newRoomId = rooms[1], transferDate = tomorrow }, token),
            HttpStatusCode.BadRequest, "DATE_IN_FUTURE");

        // Back after leaving on 20/11: the new stay cannot start before that day.
        await Done(await CheckOut(token, living.Stay));
        await Db(async db =>
        {
            (await db.Residents.SingleAsync(r => r.Id == living.Resident)).Reactivate(DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });
        var back = await Assign(token, rooms[0], living.Resident, checkIn: "2026-11-25");
        await Refused(await CheckIn(token, back, "2026-11-19"), HttpStatusCode.BadRequest, "INVALID_OCCUPANCY_DATES");
        await Done(await CheckIn(token, back, "2026-11-20"));
    }

    [Fact]
    public async Task NobodyMovesInUnderTheContractOfSomeoneWhoLeft()
    {
        var token = await Login();
        var rooms = await Rooms(2);
        var holder = await Living(token, rooms[0]);
        await Living(token, rooms[0]);
        var elsewhere = await Living(token, rooms[1]);
        await Done(await CheckOut(token, holder.Stay));

        var newcomer = await Assign(token, rooms[0], (await Resident()).Id);
        await Refused(await CheckIn(token, newcomer), HttpStatusCode.Conflict, "CONTRACT_HOLDER_LEFT");
        await Refused(await _client.Post($"/api/v1/occupancies/{elsewhere.Stay}/transfer", new { newRoomId = rooms[0], transferDate = "2026-11-25" }, token),
            HttpStatusCode.Conflict, "CONTRACT_HOLDER_LEFT");
    }

    [Fact]
    public async Task ARoommateMayArriveBeforeTheContractHolder()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        await Contract(room, (await Resident()).Id);
        var roommate = await Assign(token, room, (await Resident()).Id);
        await Done(await CheckIn(token, roommate));
    }

    [Fact]
    public async Task ARoomWithOnlyPeopleOnTheWayIsVacant()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var living = await Living(token, room);
        var waiting = await Assign(token, room, (await Resident()).Id);
        Assert.Equal("Occupied", await RoomState(room));

        await Done(await CheckOut(token, living.Stay));
        Assert.Equal("Vacant", await RoomState(room));
        Assert.True(await Represents(token, waiting));
    }

    [Fact]
    public async Task SomeoneStillWaitingGetsAnotherRoomWithoutAStayInTheFirst()
    {
        var token = await Login();
        var rooms = await Rooms(2);
        var (resident, _) = await Resident();
        var planned = DateTime.UtcNow.AddDays(20).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var stay = await Assign(token, rooms[0], resident, checkIn: planned);

        var moved = await Done(await _client.Post($"/api/v1/occupancies/{stay}/transfer", new { newRoomId = rooms[1] }, token));
        Assert.Equal(("Assigned", planned), (moved.GetProperty("status").GetString(), moved.GetProperty("checkInDate").GetString()));
        var stays = (await Done(await _client.Get($"/api/v1/residents/{resident}", token))).GetProperty("stays");
        Assert.Equal("P2", Assert.Single(stays.EnumerateArray()).GetProperty("roomCode").GetString());
        Assert.Contains("ASSIGNMENT_CHANGED", await Events(token, resident));
    }

    [Fact]
    public async Task TheHistoryFollowsTheStayAndTheRole()
    {
        var token = await Login();
        var rooms = await Rooms(2);
        var leaving = await Living(token, rooms[0]);
        var staying = await Living(token, rooms[0]);
        await Contract(rooms[1], leaving.Resident);
        var moved = await Done(await _client.Post($"/api/v1/occupancies/{leaving.Stay}/transfer", new { newRoomId = rooms[1], transferDate = "2026-11-01" }, token));
        await Done(await CheckOut(token, moved.GetProperty("id").GetGuid(), new { checkOutDate = "2026-11-20", note = "Về quê" }));

        Assert.Equal(["ASSIGNED", "REPRESENTATIVE_GIVEN", "CHECKED_IN", "TRANSFERRED", "REPRESENTATIVE_ENDED", "REPRESENTATIVE_GIVEN",
            "CHECKED_OUT", "REPRESENTATIVE_ENDED"], await Events(token, leaving.Resident));
        Assert.Equal(["ASSIGNED", "CHECKED_IN", "REPRESENTATIVE_GIVEN"], await Events(token, staying.Resident));
        Assert.Contains("Bạn đã trả phòng P2", await Told(leaving.Email));
    }

    [Fact]
    public async Task TheTemporaryResidenceNoteIsKeptUpToDateAndNeverOverflows()
    {
        var token = await Login();
        var room = (await Rooms(1))[0];
        var living = await Living(token, room);
        var note = new string('a', 300);
        Task<HttpResponseMessage> Update(string? text) => _client.Put($"/api/v1/occupancies/{living.Stay}/temporary-residence", new { note = text }, token);

        await Refused(await Update(note + "a"), HttpStatusCode.BadRequest, "NOTE_TOO_LONG");
        Assert.Equal(note, (await Done(await Update(note))).GetProperty("tempResidenceNote").GetString());
        Assert.Contains("TEMP_RESIDENCE_UPDATED", await Events(token, living.Resident));

        var left = await Done(await CheckOut(token, living.Stay, new { checkOutDate = "2026-11-20", note = new string('b', 300) }));
        Assert.Equal(300, left.GetProperty("tempResidenceNote").GetString()!.Length);
        await Refused(await Update("muộn"), HttpStatusCode.Conflict, "OCCUPANCY_ALREADY_FINISHED");
    }
}
