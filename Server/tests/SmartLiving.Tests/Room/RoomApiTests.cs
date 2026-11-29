using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Api.Extensions;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Rooms;

public sealed class RoomApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<string> Login(string email = "demo@smartliving.local")
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Body(response)).GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    private async Task<Guid> House(Guid? ownerId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var id = Guid.NewGuid();
        db.MiniHouses.Add(new MiniHouse(id, ownerId ?? DatabaseInitializer.DemoIds.Owner, $"House {id}",
            "Test address", null, null, null, null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<Guid> OtherOwner()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var id = Guid.NewGuid();
        db.Users.Add(new User(id, $"{id:N}@example.com", "Other owner", null, UserRoles.Owner,
            DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return id;
    }

    private Task<HttpResponseMessage> Create(Guid houseId, string token, string code = "A101", decimal price = 3000000, int capacity = 3) =>
        _client.Post("/api/v1/rooms", new { miniHouseId = houseId, roomCode = code, floor = 0, area = 24.5,
            monthlyPrice = price, capacity, electricMeterCode = $"E-{houseId:N}-{code.Trim()}", waterMeterCode = $"W-{houseId:N}-{code.Trim()}", description = "Test room" }, token);

    private async Task<Guid> NewRoom(Guid houseId, string token, string code = "A101")
    {
        using var response = await Create(houseId, token, code);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Body(response)).GetProperty("data").GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> Update(Guid id, string token, string code = "A102", int capacity = 2, string status = "Maintenance") =>
        _client.Put($"/api/v1/rooms/{id}", new { roomCode = code, floor = 1, area = 30,
            monthlyPrice = 3500000, capacity, status, description = "Updated", electricMeterCode = $"E2-{id:N}", waterMeterCode = $"W2-{id:N}" }, token);

    private async Task<HttpResponseMessage> Delete(Guid id, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/rooms/{id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task OwnerCanCreateListReadUpdateAndDeletePersistedRoom()
    {
        var token = await Login();
        var houseId = await House();
        var id = await NewRoom(houseId, token, " a101 ");
        var detail = await Body(await _client.Get($"/api/v1/rooms/{id}", token));
        Assert.Equal("A101", detail.GetProperty("data").GetProperty("roomCode").GetString());
        Assert.Equal("Vacant", detail.GetProperty("data").GetProperty("status").GetString());
        Assert.Equal($"E-{houseId:N}-a101", detail.GetProperty("data").GetProperty("electricMeterCode").GetString());
        Assert.Empty(detail.GetProperty("data").GetProperty("occupants").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, (await Update(id, token)).StatusCode);
        var updated = (await Body(await _client.Get($"/api/v1/rooms/{id}", token))).GetProperty("data");
        Assert.Equal("A102", updated.GetProperty("roomCode").GetString());
        Assert.Equal(3500000, updated.GetProperty("monthlyPrice").GetDecimal());
        var list = (await Body(await _client.Get($"/api/v1/rooms?miniHouseId={houseId}", token))).GetProperty("data");
        Assert.Contains(list.EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(id, token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/rooms/{id}", token)).StatusCode);
        Assert.Empty((await Body(await _client.Get($"/api/v1/rooms?miniHouseId={houseId}", token))).GetProperty("data").EnumerateArray());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        Assert.Equal(RoomStatus.Inactive, (await db.Rooms.FindAsync(id))!.Status);
    }

    [Fact]
    public async Task AMeterCodeBelongsToOnlyOneRoomInUse()
    {
        var token = await Login();
        var houseId = await House();
        var meter = $"M-{Guid.NewGuid():N}";
        Task<HttpResponseMessage> WithMeter(string code, string? electric, string? water) =>
            _client.Post("/api/v1/rooms", new { miniHouseId = houseId, roomCode = code, floor = 1, area = 20,
                monthlyPrice = 3000000, capacity = 2, electricMeterCode = electric, waterMeterCode = water }, token);
        using var first = await WithMeter("M101", meter, null);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstId = (await Body(first)).GetProperty("data").GetProperty("id").GetGuid();

        using var duplicate = await WithMeter("M102", meter.ToLowerInvariant(), null);
        using var otherUtility = await WithMeter("M103", null, meter);
        using var duplicateWater = await WithMeter("M104", null, meter);

        // BR-15: the same electricity meter cannot serve two rooms; water meters are a separate set.
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await Body(duplicate);
        Assert.Equal("METER_CODE_IN_USE", problem.GetProperty("code").GetString());
        Assert.Equal("electricMeterCode", problem.GetProperty("field").GetString());
        Assert.Equal(HttpStatusCode.Created, otherUtility.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateWater.StatusCode);

        // Once the first room is no longer in use, its meter can be linked again.
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(firstId, token)).StatusCode);
        using var reused = await WithMeter("M105", meter, null);
        Assert.Equal(HttpStatusCode.Created, reused.StatusCode);
    }

    [Fact]
    public async Task RoomDetailsShowOnlyResidentsWhoHaveCheckedInAndStillLiveThere()
    {
        var token = await Login();
        var houseId = await House();
        var roomId = await NewRoom(houseId, token);
        var otherRoomId = await NewRoom(houseId, token, "A102");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var occupants = new[]
            {
                (roomId, "Representative", OccupancyStatus.Active, true),
                (roomId, "Another resident", OccupancyStatus.Active, false),
                (roomId, "Awaiting check-in", OccupancyStatus.Assigned, false),
                (roomId, "Former resident", OccupancyStatus.CheckedOut, false),
                (roomId, "Transferred resident", OccupancyStatus.Transferred, false),
                (otherRoomId, "Other room resident", OccupancyStatus.Active, false),
            };
            foreach (var (targetRoom, name, status, representative) in occupants)
            {
                var id = Guid.NewGuid();
                var now = DateTime.UtcNow;
                db.Residents.Add(new Resident(id, DatabaseInitializer.DemoIds.Owner, null, name, id.ToString("N"), null, null, null, now));
                await db.SaveChangesAsync();
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Occupancies (Id, RoomId, ResidentId, CheckInDate, IsRepresentative, Status, CreatedAt, UpdatedAt, RowVersion) VALUES ({Guid.NewGuid()}, {targetRoom}, {id}, {"2026-01-01"}, {representative}, {status}, {now}, {now}, {new byte[] { 1 }})");
            }
        }

        using var response = await _client.Get($"/api/v1/rooms/{roomId}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = (await Body(response)).GetProperty("data");
        Assert.Equal("Test room", detail.GetProperty("description").GetString());
        var current = detail.GetProperty("occupants").EnumerateArray().ToArray();
        Assert.Equal(["Representative", "Another resident"], current.Select(row => row.GetProperty("fullName").GetString()));
        Assert.True(current[0].GetProperty("isRepresentative").GetBoolean());
        Assert.Equal("2026-01-01", current[0].GetProperty("checkInDate").GetString());

        using var listResponse = await _client.Get($"/api/v1/rooms?miniHouseId={houseId}", token);
        var list = (await Body(listResponse)).GetProperty("data");
        Assert.All(list.EnumerateArray(), row => Assert.False(row.TryGetProperty("occupants", out _)));
    }

    [Fact]
    public async Task OwnerCannotAccessAnotherOwnersHousesOrRoomsByAnyRoute()
    {
        var token = await Login();
        var otherOwner = await OtherOwner();
        var otherHouse = await House(otherOwner);
        var id = await NewRoom(otherHouse, await Login($"{otherOwner:N}@example.com"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/rooms?miniHouseId={otherHouse}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/rooms/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(otherHouse, token, "NEW")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Update(id, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete(id, token)).StatusCode);
        var list = (await Body(await _client.Get("/api/v1/rooms", token))).GetProperty("data");
        Assert.DoesNotContain(list.EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
        var houses = (await Body(await _client.Get("/api/v1/rooms/houses", token))).GetProperty("data");
        Assert.DoesNotContain(houses.EnumerateArray(), h => h.GetProperty("id").GetGuid() == otherHouse);
        // Permission Matrix FE-04: rooms are managed by owners only; administrators are refused too.
        var admin = await Login("admin@smartliving.local");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/rooms/{id}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/rooms", admin)).StatusCode);
    }

    [Theory]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    [InlineData("provider@smartliving.local")]
    public async Task NonManagementRolesCannotUseRoomRoutes(string email)
    {
        var token = await Login(email);
        var houseId = await House();
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/rooms", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/rooms/houses", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/rooms/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(houseId, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Update(id, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete(id, token)).StatusCode);
    }

    [Fact]
    public async Task AnonymousRoomRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/rooms")).StatusCode);

    [Fact]
    public async Task RoomCodeIsUniquePerHouseOnCreateAndUpdateIncludingInactiveRooms()
    {
        var token = await Login();
        var house = await House();
        var first = await NewRoom(house, token);
        Assert.Equal(HttpStatusCode.Conflict, (await Create(house, token, " a101 ")).StatusCode);
        var second = await NewRoom(house, token, "A102");
        Assert.Equal(HttpStatusCode.Conflict, (await Update(second, token, "a101")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Update(first, token, "A101")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Create(await House(), token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(first, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Create(house, token)).StatusCode);
    }

    [Theory]
    [InlineData("", 3000000, 2)]
    [InlineData("ROOM", 0, 2)]
    [InlineData("ROOM", -1, 2)]
    [InlineData("ROOM", 3000000, 0)]
    [InlineData("ROOM", 3000000, 21)]
    public async Task InvalidCreateDoesNotPersistRoom(string code, decimal price, int capacity)
    {
        var token = await Login();
        var house = await House();
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(house, token, code, price, capacity)).StatusCode);
        Assert.Empty((await Body(await _client.Get($"/api/v1/rooms?miniHouseId={house}", token))).GetProperty("data").EnumerateArray());
    }

    [Fact]
    public async Task CannotAssignOccupiedStatusFromRoomEditor()
    {
        var token = await Login();
        var id = await NewRoom(await House(), token);
        Assert.Equal(HttpStatusCode.Conflict, (await Update(id, token, status: "Occupied")).StatusCode);
        Assert.Equal("Vacant", (await Body(await _client.Get($"/api/v1/rooms/{id}", token))).GetProperty("data").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await Update(id, token, status: "Inactive")).StatusCode);
    }

    [Fact]
    public async Task CurrentOccupantsBlockDeletionCapacityReductionAndManualStatusChanges()
    {
        var token = await Login();
        var house = await House();
        var roomId = await NewRoom(house, token);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            for (var i = 0; i < 2; i++)
            {
                var residentId = Guid.NewGuid();
                db.Residents.Add(new Resident(residentId, DatabaseInitializer.DemoIds.Owner, null, "Resident", residentId.ToString("N"), null, null, null, DateTime.UtcNow));
                await db.SaveChangesAsync();
                var occupancyId = Guid.NewGuid();
                var now = DateTime.UtcNow;
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Occupancies (Id, RoomId, ResidentId, CheckInDate, IsRepresentative, Status, CreatedAt, UpdatedAt, RowVersion) VALUES ({occupancyId}, {roomId}, {residentId}, {"2026-01-01"}, {false}, {"Assigned"}, {now}, {now}, {new byte[] { 1 }})");
            }
        }
        Assert.Equal(HttpStatusCode.Conflict, (await Delete(roomId, token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Update(roomId, token, capacity: 1, status: "Vacant")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Update(roomId, token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Update(roomId, token, capacity: 2, status: "Vacant")).StatusCode);
    }

    [Fact]
    public async Task ActiveContractBlocksDeletionAndHistoricalContractIsPreserved()
    {
        var token = await Login();
        var house = await House();
        var roomId = await NewRoom(house, token);
        var contractId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var residentId = Guid.NewGuid();
            db.Residents.Add(new Resident(residentId, DatabaseInitializer.DemoIds.Owner, null, "Resident", residentId.ToString("N"), null, null, null, DateTime.UtcNow));
            await db.SaveChangesAsync();
            var now = DateTime.UtcNow;
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Contracts (Id, ContractNo, MiniHouseId, RoomId, ResidentId, StartDate, EndDate, MonthlyRent, DepositAmount, PaymentDueDay, Status, CreatedBy, CreatedAt, UpdatedAt, RowVersion) VALUES ({contractId}, {contractId.ToString("N")[..20]}, {house}, {roomId}, {residentId}, {"2026-01-01"}, {"2027-01-01"}, {3000000}, {0}, {5}, {"Active"}, {DatabaseInitializer.DemoIds.Owner}, {now}, {now}, {new byte[] { 1 }})");
        }
        Assert.Equal(HttpStatusCode.Conflict, (await Delete(roomId, token)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Contracts SET Status = {"Expired"} WHERE Id = {contractId}");
        }
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(roomId, token)).StatusCode);
        using var check = factory.Services.CreateScope();
        Assert.True(await check.ServiceProvider.GetRequiredService<SmartLivingDbContext>().Contracts.AnyAsync(c => c.Id == contractId));
    }
}
