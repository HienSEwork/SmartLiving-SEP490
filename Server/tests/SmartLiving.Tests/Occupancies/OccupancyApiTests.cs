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

/// <summary>FE-06 assign, check-in, check-out, representative, transfer and cancel (UC-25 … UC-30).</summary>
public sealed class OccupancyApiTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        (await Body(response)).GetProperty("data");

    private static async Task<string> Code(HttpResponseMessage response) =>
        (await Body(response)).GetProperty("code").GetString()!;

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

    /// <summary>A Mini-House of <paramref name="ownerId"/> with rooms of the given capacities.</summary>
    private Task<Guid[]> Rooms(Guid? ownerId = null, params int[] capacities) => Db(async db =>
    {
        var now = DateTime.UtcNow;
        var houseId = Guid.NewGuid();
        db.MiniHouses.Add(new MiniHouse(houseId, ownerId ?? DatabaseInitializer.DemoIds.Owner, $"House {houseId:N}",
            "Test address", null, null, null, null, null, now));
        var ids = capacities.Select((capacity, i) =>
        {
            var room = new Room(Guid.NewGuid(), houseId, $"R{i + 1}", 1, 20m, 3_000_000m, capacity, now);
            db.Rooms.Add(room);
            return room.Id;
        }).ToArray();
        await db.SaveChangesAsync();
        return ids;
    });

    private Task<Guid> Resident(Guid? ownerId = null) => Db(async db =>
    {
        var id = Guid.NewGuid();
        db.Residents.Add(new Resident(id, ownerId ?? DatabaseInitializer.DemoIds.Owner, null, $"Resident {id:N}",
            id.ToString("N")[..12], "0901234567", null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return id;
    });

    private Task<string> RoomStatus(Guid roomId) =>
        Db(async db => (await db.Rooms.AsNoTracking().SingleAsync(r => r.Id == roomId)).Status);

    private Task<HttpResponseMessage> Assign(string token, Guid roomId, Guid residentId, bool representative = false, string checkIn = "2026-10-01") =>
        _client.Post("/api/v1/occupancies/assign", new { roomId, residentId, checkInDate = checkIn, isRepresentative = representative }, token);

    private async Task<Guid> NewOccupancy(string token, Guid roomId, Guid residentId, bool representative = false, bool checkIn = false)
    {
        using var response = await Assign(token, roomId, residentId, representative);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await Data(response)).GetProperty("id").GetGuid();
        if (checkIn)
        {
            using var checkedIn = await CheckIn(token, id);
            Assert.Equal(HttpStatusCode.OK, checkedIn.StatusCode);
        }
        return id;
    }

    /// <summary>Check-in after making sure the room has an Active rental contract (BR-20).</summary>
    private async Task<HttpResponseMessage> CheckIn(string token, Guid id)
    {
        await EnsureRoomContract(id);
        return await CheckInWithoutContract(token, id);
    }

    private Task<HttpResponseMessage> CheckInWithoutContract(string token, Guid id) =>
        _client.Post($"/api/v1/occupancies/{id}/check-in", new { checkInDate = "2026-10-01" }, token);

    private Task<int> EnsureRoomContract(Guid occupancyId) => Db(async db =>
    {
        var occupancy = await db.Occupancies.AsNoTracking().SingleOrDefaultAsync(o => o.Id == occupancyId);
        if (occupancy is null || await db.Set<RentalContract>().AnyAsync(c => c.RoomId == occupancy.RoomId && c.Status == ContractStatus.Active))
        {
            return 0;
        }
        var room = await db.Rooms.AsNoTracking().SingleAsync(r => r.Id == occupancy.RoomId);
        var house = await db.MiniHouses.AsNoTracking().SingleAsync(h => h.Id == room.MiniHouseId);
        db.Add(new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], room.MiniHouseId, room.Id, occupancy.ResidentId,
            new DateOnly(2026, 9, 1), new DateOnly(2027, 8, 31), 3_000_000m, 3_000_000m, 5, house.OwnerId, DateTime.UtcNow,
            status: ContractStatus.Active));
        return await db.SaveChangesAsync();
    });

    /// <summary>An Active contract of <paramref name="roomId"/> held by the resident of <paramref name="occupancyId"/>.</summary>
    private Task<int> ContractFor(Guid roomId, Guid occupancyId, DateOnly? start = null) => Db(async db =>
    {
        var occupancy = await db.Occupancies.AsNoTracking().SingleAsync(o => o.Id == occupancyId);
        var room = await db.Rooms.AsNoTracking().SingleAsync(r => r.Id == roomId);
        var house = await db.MiniHouses.AsNoTracking().SingleAsync(h => h.Id == room.MiniHouseId);
        var from = start ?? new DateOnly(2026, 9, 1);
        db.Add(new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], room.MiniHouseId, room.Id, occupancy.ResidentId,
            from, from.AddYears(1).AddDays(-1), 3_000_000m, 3_000_000m, 5, house.OwnerId, DateTime.UtcNow, status: ContractStatus.Active));
        return await db.SaveChangesAsync();
    });

    private Task<int> SetRoomStatus(Guid roomId, string status) => Db(async db =>
    {
        var room = await db.Rooms.SingleAsync(r => r.Id == roomId);
        room.SetStatus(status, DateTime.UtcNow);
        return await db.SaveChangesAsync();
    });

    private Task<HttpResponseMessage> CheckOut(string token, Guid id, string date = "2026-10-20") =>
        _client.Post($"/api/v1/occupancies/{id}/check-out", new { checkOutDate = date, note = "Moved out" }, token);

    private Task<HttpResponseMessage> Transfer(string token, Guid id, Guid newRoomId, bool representative = false) =>
        _client.Post($"/api/v1/occupancies/{id}/transfer", new { newRoomId, transferDate = "2026-10-15", isRepresentative = representative }, token);

    private Task<HttpResponseMessage> SetRepresentative(string token, Guid id, bool value = true) =>
        _client.Post($"/api/v1/occupancies/{id}/representative", new { isRepresentative = value }, token);

    private async Task<HttpResponseMessage> Cancel(string token, Guid id)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/occupancies/{id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task AssignCheckInAndCheckOutMoveTheRoomBetweenVacantAndOccupied()
    {
        var token = await Login();
        var room = (await Rooms(null, 2))[0];
        var resident = await Resident();

        using var assigned = await Assign(token, room, resident, representative: true);
        Assert.Equal(HttpStatusCode.Created, assigned.StatusCode);
        var occupancy = await Data(assigned);
        var id = occupancy.GetProperty("id").GetGuid();
        Assert.Equal("Assigned", occupancy.GetProperty("status").GetString());
        Assert.Equal("R1", occupancy.GetProperty("roomCode").GetString());
        Assert.Equal("Vacant", await RoomStatus(room));

        using var checkedIn = await CheckIn(token, id);
        Assert.Equal(HttpStatusCode.OK, checkedIn.StatusCode);
        Assert.Equal("Active", (await Data(checkedIn)).GetProperty("status").GetString());
        Assert.Equal("Occupied", await RoomStatus(room));

        var list = await Data(await _client.Get($"/api/v1/occupancies?roomId={room}&status=Active", token));
        Assert.Equal(id, Assert.Single(list.EnumerateArray()).GetProperty("id").GetGuid());

        using var checkedOut = await CheckOut(token, id);
        Assert.Equal(HttpStatusCode.OK, checkedOut.StatusCode);
        var after = await Data(checkedOut);
        Assert.Equal("CheckedOut", after.GetProperty("status").GetString());
        Assert.Equal("2026-10-20", after.GetProperty("checkOutDate").GetString());
        Assert.False(after.GetProperty("isRepresentative").GetBoolean());

        // The last occupant left, so the room is vacant again. Leaving also ends the resident record: renting
        // again means adding the resident anew (FE-05), not assigning the old record.
        Assert.Equal("Vacant", await RoomStatus(room));
        using var again = await Assign(token, room, resident);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("RESIDENT_INACTIVE", (await Body(again)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task RoomStaysOccupiedWhileOtherResidentsRemain()
    {
        var token = await Login();
        var room = (await Rooms(null, 2))[0];
        var first = await NewOccupancy(token, room, await Resident(), checkIn: true);
        await NewOccupancy(token, room, await Resident(), checkIn: true);

        Assert.Equal(HttpStatusCode.OK, (await CheckOut(token, first)).StatusCode);
        Assert.Equal("Occupied", await RoomStatus(room));
    }

    [Fact]
    public async Task AssignmentEnforcesCapacityOneActiveRoomPerResidentAndOneRepresentative()
    {
        var token = await Login();
        var rooms = await Rooms(null, 1, 3);
        var resident = await Resident();
        await NewOccupancy(token, rooms[0], resident);

        using var full = await Assign(token, rooms[0], await Resident());
        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        Assert.Equal("ROOM_CAPACITY_EXCEEDED", await Code(full));

        using var twice = await Assign(token, rooms[1], resident);
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        Assert.Equal("RESIDENT_ALREADY_ACTIVE", await Code(twice));

        await NewOccupancy(token, rooms[1], await Resident(), representative: true);
        using var secondRep = await Assign(token, rooms[1], await Resident(), representative: true);
        Assert.Equal(HttpStatusCode.Conflict, secondRep.StatusCode);
        Assert.Equal("REPRESENTATIVE_ALREADY_EXISTS", await Code(secondRep));

        Assert.Equal(HttpStatusCode.NotFound, (await Assign(token, rooms[1], Guid.NewGuid())).StatusCode);
    }

    [Fact]
    public async Task InactiveRoomCannotReceiveResidents()
    {
        var token = await Login();
        var room = (await Rooms(null, 2))[0];
        await Db(async db =>
        {
            (await db.Rooms.SingleAsync(r => r.Id == room)).Deactivate(DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });

        using var response = await Assign(token, room, await Resident());
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ROOM_INACTIVE", await Code(response));
    }

    [Fact]
    public async Task DesignatingANewRepresentativeReplacesThePreviousOne()
    {
        var token = await Login();
        var room = (await Rooms(null, 3))[0];
        var first = await NewOccupancy(token, room, await Resident(), representative: true, checkIn: true);
        var second = await NewOccupancy(token, room, await Resident(), checkIn: true);

        using var response = await SetRepresentative(token, second);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await Data(response)).GetProperty("isRepresentative").GetBoolean());

        var firstNow = await Data(await _client.Get($"/api/v1/occupancies/{first}", token));
        Assert.False(firstNow.GetProperty("isRepresentative").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, (await SetRepresentative(token, second, false)).StatusCode);
        Assert.False((await Data(await _client.Get($"/api/v1/occupancies/{second}", token))).GetProperty("isRepresentative").GetBoolean());
    }

    private async Task<bool> IsRepresentative(string token, Guid id) =>
        (await Data(await _client.Get($"/api/v1/occupancies/{id}", token))).GetProperty("isRepresentative").GetBoolean();

    [Fact]
    public async Task WhenTheRepresentativeChecksOutARoommateAlreadyLivingThereTakesOver()
    {
        var token = await Login();
        var room = (await Rooms(null, 3))[0];
        var representative = await NewOccupancy(token, room, await Resident(), representative: true, checkIn: true);
        var waiting = await NewOccupancy(token, room, await Resident());
        var living = await NewOccupancy(token, room, await Resident(), checkIn: true);

        Assert.Equal(HttpStatusCode.OK, (await CheckOut(token, representative)).StatusCode);

        // BR-23: a resident who already lives in the room is preferred over one still waiting to move in.
        Assert.True(await IsRepresentative(token, living));
        Assert.False(await IsRepresentative(token, waiting));
        Assert.False(await IsRepresentative(token, representative));
    }

    [Fact]
    public async Task WhenTheRepresentativeMovesOutOrIsCancelledTheRoomKeepsARepresentative()
    {
        var token = await Login();
        var rooms = await Rooms(null, 2, 2, 2);

        var moving = await NewOccupancy(token, rooms[0], await Resident(), representative: true, checkIn: true);
        var staying = await NewOccupancy(token, rooms[0], await Resident(), checkIn: true);
        await ContractFor(rooms[1], moving);
        Assert.Equal(HttpStatusCode.Created, (await Transfer(token, moving, rooms[1], representative: true)).StatusCode);
        Assert.True(await IsRepresentative(token, staying));

        var cancelled = await NewOccupancy(token, rooms[2], await Resident(), representative: true);
        var other = await NewOccupancy(token, rooms[2], await Resident());
        Assert.Equal(HttpStatusCode.OK, (await Cancel(token, cancelled)).StatusCode);
        Assert.True(await IsRepresentative(token, other));
    }

    [Fact]
    public async Task AnOrdinaryRoommateLeavingDoesNotChangeTheRepresentative()
    {
        var token = await Login();
        var room = (await Rooms(null, 3))[0];
        var representative = await NewOccupancy(token, room, await Resident(), representative: true, checkIn: true);
        var roommate = await NewOccupancy(token, room, await Resident(), checkIn: true);

        Assert.Equal(HttpStatusCode.OK, (await CheckOut(token, roommate)).StatusCode);
        Assert.True(await IsRepresentative(token, representative));
    }

    [Fact]
    public async Task TransferClosesTheOldStayAndOpensALinkedOneInTheNewRoom()
    {
        var token = await Login();
        var rooms = await Rooms(null, 2, 2);
        var id = await NewOccupancy(token, rooms[0], await Resident(), representative: true, checkIn: true);

        // BR-20: the destination has no contract yet, so a resident living here cannot move straight in.
        using var noContract = await Transfer(token, id, rooms[1], representative: true);
        Assert.Equal(HttpStatusCode.Conflict, noContract.StatusCode);
        Assert.Equal("CONTRACT_REQUIRED", await Code(noContract));

        await ContractFor(rooms[1], id);
        using var response = await Transfer(token, id, rooms[1], representative: true);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var moved = await Data(response);
        Assert.Equal(rooms[1], moved.GetProperty("roomId").GetGuid());
        Assert.Equal("Active", moved.GetProperty("status").GetString());
        Assert.Equal(id, moved.GetProperty("transferredFromId").GetGuid());
        Assert.True(moved.GetProperty("isRepresentative").GetBoolean());

        var old = await Data(await _client.Get($"/api/v1/occupancies/{id}", token));
        Assert.Equal("Transferred", old.GetProperty("status").GetString());
        Assert.Equal("2026-10-15", old.GetProperty("checkOutDate").GetString());
        Assert.False(old.GetProperty("isRepresentative").GetBoolean());

        Assert.Equal("Vacant", await RoomStatus(rooms[0]));
        Assert.Equal("Occupied", await RoomStatus(rooms[1]));
    }

    [Fact]
    public async Task TransferRejectsTheSameRoomAFullRoomAndAFinishedStay()
    {
        var token = await Login();
        var rooms = await Rooms(null, 2, 1);
        var id = await NewOccupancy(token, rooms[0], await Resident(), checkIn: true);
        await NewOccupancy(token, rooms[1], await Resident(), checkIn: true);

        using var same = await Transfer(token, id, rooms[0]);
        Assert.Equal(HttpStatusCode.BadRequest, same.StatusCode);
        Assert.Equal("SAME_ROOM_TRANSFER", await Code(same));

        using var full = await Transfer(token, id, rooms[1]);
        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        Assert.Equal("ROOM_CAPACITY_EXCEEDED", await Code(full));

        Assert.Equal(HttpStatusCode.OK, (await CheckOut(token, id)).StatusCode);
        using var finished = await Transfer(token, id, (await Rooms(null, 2))[0]);
        Assert.Equal(HttpStatusCode.Conflict, finished.StatusCode);
        Assert.Equal("OCCUPANCY_NOT_TRANSFERABLE", await Code(finished));
    }

    [Fact]
    public async Task CheckInNeedsAnActiveContractForTheRoom()
    {
        var token = await Login();
        var room = (await Rooms(null, 2))[0];
        var id = await NewOccupancy(token, room, await Resident());

        using var refused = await CheckInWithoutContract(token, id);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("CONTRACT_REQUIRED", await Code(refused));
        Assert.Equal("Vacant", await RoomStatus(room));

        // One Active contract covers the room: the responsible resident and the roommates check in under it.
        Assert.Equal(HttpStatusCode.OK, (await CheckIn(token, id)).StatusCode);
        var roommate = await NewOccupancy(token, room, await Resident());
        Assert.Equal(HttpStatusCode.OK, (await CheckInWithoutContract(token, roommate)).StatusCode);
    }

    [Fact]
    public async Task CheckInNeedsTheContractToBeInForceOnThatDay()
    {
        var token = await Login();
        var room = (await Rooms(null, 2))[0];
        var id = await NewOccupancy(token, room, await Resident());
        await ContractFor(room, id, new DateOnly(2027, 1, 1));

        // The contract starts in 2027: nobody moves in under it on 01/10/2026.
        using var early = await CheckInWithoutContract(token, id);
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("CONTRACT_REQUIRED", await Code(early));
        Assert.Equal("Vacant", await RoomStatus(room));
    }

    [Fact]
    public async Task NobodyNewMovesIntoARoomUnderMaintenance()
    {
        var token = await Login();
        var rooms = await Rooms(null, 2, 2);
        var living = await NewOccupancy(token, rooms[0], await Resident(), checkIn: true);
        var waiting = await NewOccupancy(token, rooms[1], await Resident());
        await ContractFor(rooms[1], waiting);
        await SetRoomStatus(rooms[1], SmartLiving.Domain.Entities.RoomStatus.Maintenance);

        using var assign = await _client.Post("/api/v1/occupancies/assign", new { roomId = rooms[1], residentId = await Resident(), checkInDate = "2026-10-01", isRepresentative = false }, token);
        Assert.Equal("ROOM_UNDER_MAINTENANCE", await Code(assign));
        using var checkIn = await CheckInWithoutContract(token, waiting);
        Assert.Equal("ROOM_UNDER_MAINTENANCE", await Code(checkIn));
        using var transfer = await Transfer(token, living, rooms[1]);
        Assert.Equal("ROOM_UNDER_MAINTENANCE", await Code(transfer));
    }

    [Fact]
    public async Task CheckOutBeforeCheckInDateIsRejected()
    {
        var token = await Login();
        var id = await NewOccupancy(token, (await Rooms(null, 2))[0], await Resident(), checkIn: true);

        using var response = await CheckOut(token, id, "2026-09-01");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_OCCUPANCY_DATES", await Code(response));
    }

    [Fact]
    public async Task OnlyAnAssignedStayCanBeCancelledOrCheckedIn()
    {
        var token = await Login();
        var room = (await Rooms(null, 3))[0];
        var assigned = await NewOccupancy(token, room, await Resident());
        var active = await NewOccupancy(token, room, await Resident(), checkIn: true);

        using var cancelActive = await Cancel(token, active);
        Assert.Equal(HttpStatusCode.Conflict, cancelActive.StatusCode);
        Assert.Equal("CANNOT_CANCEL_OCCUPANCY", await Code(cancelActive));

        using var checkInAgain = await CheckIn(token, active);
        Assert.Equal(HttpStatusCode.Conflict, checkInAgain.StatusCode);
        Assert.Equal("OCCUPANCY_NOT_ASSIGNED", await Code(checkInAgain));

        Assert.Equal(HttpStatusCode.OK, (await Cancel(token, assigned)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/occupancies/{assigned}", token)).StatusCode);
    }

    [Fact]
    public async Task OwnerCannotTouchAnotherOwnersOccupancies()
    {
        var token = await Login();
        var otherEmail = $"{Guid.NewGuid():N}@example.com";
        var otherOwner = await Db(async db =>
        {
            var id = Guid.NewGuid();
            db.Users.Add(new User(id, otherEmail, "Other owner", null, UserRoles.Owner,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
            await db.SaveChangesAsync();
            return id;
        });
        var room = (await Rooms(otherOwner, 2))[0];
        var resident = await Resident(otherOwner);

        Assert.Equal(HttpStatusCode.Forbidden, (await Assign(token, room, resident)).StatusCode);
        var id = await NewOccupancy(await Login(otherEmail), room, resident);

        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/occupancies/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await CheckIn(token, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Cancel(token, id)).StatusCode);
        var mine = await Data(await _client.Get("/api/v1/occupancies", token));
        Assert.DoesNotContain(mine.EnumerateArray(), o => o.GetProperty("id").GetGuid() == id);
    }

    /// <summary>Permission Matrix FE-06: occupancy is owner-only, administrators included in the refusal.</summary>
    [Theory]
    [InlineData("admin@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    [InlineData("provider@smartliving.local")]
    public async Task OnlyOwnersCanUseOccupancyRoutes(string email)
    {
        var token = await Login(email);
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/occupancies", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Assign(token, Guid.NewGuid(), Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await CheckOut(token, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Transfer(token, id, Guid.NewGuid())).StatusCode);
    }

    [Fact]
    public async Task AnonymousRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/occupancies")).StatusCode);
}
