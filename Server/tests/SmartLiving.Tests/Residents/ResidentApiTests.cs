using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.Residents;

/// <summary>FE-05 add, view, update and remove residents (UC-21 … UC-24) in the owner's scope.</summary>
public sealed class ResidentApiTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");
    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;
    private static async Task<string?> Field(HttpResponseMessage response) => (await Body(response)).GetProperty("field").GetString();

    private static string NewIdentity() => Random.Shared.NextInt64(100_000_000_000, 999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);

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

    private Task<(Guid Id, string Email)> NewUser(string role) => Db(async db =>
    {
        var id = Guid.NewGuid();
        var email = $"{id:N}@example.com";
        db.Users.Add(new User(id, email, "Người dùng thử", null, role, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (id, email);
    });

    private Task<Guid> Room(Guid? ownerId = null) => Db(async db =>
    {
        var houseId = Guid.NewGuid();
        db.MiniHouses.Add(new MiniHouse(houseId, ownerId ?? DatabaseInitializer.DemoIds.Owner, $"Nhà trọ {houseId:N}",
            "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ", null, null, DateTime.UtcNow));
        var room = new Room(Guid.NewGuid(), houseId, "B201", 2, 22m, 3_000_000m, 2, DateTime.UtcNow);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room.Id;
    });

    private Task<HttpResponseMessage> Create(string token, string? identityNo = null, string fullName = "Nguyễn Thị Hồng",
        string? phone = "0912345678", string? accountEmail = null, string? gender = "Female") =>
        _client.Post("/api/v1/residents", new { fullName, identityNo = identityNo ?? NewIdentity(), phone,
            email = "hong@example.com", dateOfBirth = "2003-05-12", gender, hometownAddress = "Vĩnh Long",
            emergencyContactName = "Nguyễn Văn Bình", emergencyContactPhone = "0987654321", accountEmail }, token);

    private async Task<Guid> NewResident(string token, string? identityNo = null)
    {
        using var response = await Create(token, identityNo);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Data(response)).GetProperty("id").GetGuid();
    }

    private async Task<HttpResponseMessage> Delete(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task OwnerAddsViewsUpdatesAndRemovesAResident()
    {
        var token = await Login();
        var identity = NewIdentity();
        using var created = await Create(token, $" {identity} ", "  Nguyễn Thị Hồng  ");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var resident = await Data(created);
        var id = resident.GetProperty("id").GetGuid();
        Assert.Equal("Nguyễn Thị Hồng", resident.GetProperty("fullName").GetString());
        Assert.Equal(identity, resident.GetProperty("identityNo").GetString());
        Assert.Equal("Active", resident.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, resident.GetProperty("currentRoomCode").ValueKind);

        var listed = await Data(await _client.Get($"/api/v1/residents?search={identity}", token));
        Assert.Equal(id, Assert.Single(listed.EnumerateArray()).GetProperty("id").GetGuid());

        using var updated = await _client.Put($"/api/v1/residents/{id}", new { fullName = "Nguyễn Thị Hồng Nhung", identityNo = identity, phone = "+84912345678" }, token);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Nguyễn Thị Hồng Nhung", (await Data(updated)).GetProperty("fullName").GetString());

        using var removed = await Delete($"/api/v1/residents/{id}", token);
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        Assert.Equal("Inactive", (await Data(removed)).GetProperty("status").GetString());

        // The record stays readable but can no longer be edited, removed again or given a room.
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/residents/{id}", token)).StatusCode);
        using var editInactive = await _client.Put($"/api/v1/residents/{id}", new { fullName = "X", identityNo = identity }, token);
        Assert.Equal("RESIDENT_INACTIVE", await Code(editInactive));
        Assert.Equal("RESIDENT_ALREADY_INACTIVE", await Code(await Delete($"/api/v1/residents/{id}", token)));
        using var assign = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = await Room(), residentId = id, checkInDate = "2026-11-01", isRepresentative = false }, token);
        Assert.Equal(HttpStatusCode.Conflict, assign.StatusCode);
        Assert.Equal("RESIDENT_INACTIVE", await Code(assign));
    }

    [Theory]
    [InlineData("", "001203000111", "0912345678", "Female", "MSG02", "fullName")]
    [InlineData("Lê Văn An", "", "0912345678", "Female", "MSG02", "identityNo")]
    [InlineData("Lê Văn An", "12345", "0912345678", "Female", "MSG03", "identityNo")]
    [InlineData("Lê Văn An", "001203000112", "12345", "Female", "MSG03", "phone")]
    [InlineData("Lê Văn An", "001203000113", "0912345678", "Unknown", "MSG03", "gender")]
    public async Task InvalidInputIsRejectedWithTheField(string fullName, string identityNo, string phone, string gender, string code, string field)
    {
        var token = await Login();
        using var response = await Create(token, identityNo, fullName, phone, gender: gender);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await Body(response);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Equal(field, body.GetProperty("field").GetString());
    }

    [Fact]
    public async Task IdentityNumberIsUniquePerOwner()
    {
        var token = await Login();
        var identity = NewIdentity();
        var first = await NewResident(token, identity);

        using var duplicate = await Create(token, identity);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var body = await Body(duplicate);
        Assert.Equal("MSG04", body.GetProperty("code").GetString());
        Assert.Equal("identityNo", body.GetProperty("field").GetString());

        var second = await NewResident(token);
        using var takeOver = await _client.Put($"/api/v1/residents/{second}", new { fullName = "Trần Văn Nam", identityNo = identity }, token);
        Assert.Equal("MSG04", await Code(takeOver));

        // Another owner keeps their own list: the same person may rent from them too.
        var (_, otherEmail) = await NewUser(UserRoles.Owner);
        using var otherOwner = await Create(await Login(otherEmail), identity);
        Assert.Equal(HttpStatusCode.Created, otherOwner.StatusCode);
        Assert.NotEqual(first, (await Data(otherOwner)).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task AResidentAppAccountCanBeLinkedOnce()
    {
        var token = await Login();
        var (accountId, accountEmail) = await NewUser(UserRoles.Resident);

        using var linked = await Create(token, accountEmail: accountEmail.ToUpperInvariant());
        Assert.Equal(HttpStatusCode.Created, linked.StatusCode);
        var data = await Data(linked);
        Assert.Equal(accountId, data.GetProperty("userId").GetGuid());
        Assert.Equal(accountEmail, data.GetProperty("accountEmail").GetString());

        using var again = await Create(token, accountEmail: accountEmail);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("accountEmail", await Field(again));

        using var notAResident = await Create(token, accountEmail: "demo@smartliving.local");
        Assert.Equal(HttpStatusCode.BadRequest, notAResident.StatusCode);
        Assert.Equal("accountEmail", await Field(notAResident));
    }

    [Fact]
    public async Task RemovalWaitsForTheRoomAndTheContract()
    {
        var token = await Login();
        var room = await Room();
        var id = await NewResident(token);

        using var assigned = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = room, residentId = id, checkInDate = "2026-11-01", isRepresentative = true }, token);
        var occupancy = (await Data(assigned)).GetProperty("id").GetGuid();
        using var contract = await _client.Post("/api/v1/contracts", new { roomId = room, residentId = id, startDate = "2026-11-01",
            endDate = "2027-10-31", monthlyRent = 3_000_000m, depositAmount = 3_000_000m, paymentDueDay = 5 }, token);
        var contractId = (await Data(contract)).GetProperty("id").GetGuid();

        var detail = await Data(await _client.Get($"/api/v1/residents/{id}", token));
        Assert.Equal("B201", detail.GetProperty("resident").GetProperty("currentRoomCode").GetString());
        Assert.Equal("Assigned", detail.GetProperty("resident").GetProperty("occupancyStatus").GetString());
        Assert.Equal("Draft", detail.GetProperty("resident").GetProperty("contractStatus").GetString());
        Assert.Single(detail.GetProperty("stays").EnumerateArray());
        Assert.Single(detail.GetProperty("contracts").EnumerateArray());

        Assert.Equal("RESIDENT_HAS_OCCUPANCY", await Code(await Delete($"/api/v1/residents/{id}", token)));
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/occupancies/{occupancy}", token)).StatusCode);
        Assert.Equal("RESIDENT_HAS_CONTRACT", await Code(await Delete($"/api/v1/residents/{id}", token)));
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/contracts/{contractId}/terminate", new { reason = "Không thuê nữa" }, token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/residents/{id}", token)).StatusCode);
    }

    [Fact]
    public async Task OwnersSeeAndManageOnlyTheirOwnResidents()
    {
        var token = await Login();
        var (_, otherEmail) = await NewUser(UserRoles.Owner);
        var theirs = await NewResident(await Login(otherEmail));

        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/residents/{theirs}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Put($"/api/v1/residents/{theirs}", new { fullName = "X", identityNo = NewIdentity() }, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete($"/api/v1/residents/{theirs}", token)).StatusCode);
        var mine = await Data(await _client.Get("/api/v1/residents", token));
        Assert.DoesNotContain(mine.EnumerateArray(), r => r.GetProperty("id").GetGuid() == theirs);

        // BR-19: another owner's resident cannot be put in my room either.
        using var assign = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = await Room(), residentId = theirs, checkInDate = "2026-11-01", isRepresentative = false }, token);
        Assert.Equal(HttpStatusCode.Forbidden, assign.StatusCode);
        Assert.Equal("RESIDENT_ACCESS_DENIED", await Code(assign));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/residents/{Guid.NewGuid()}", token)).StatusCode);
    }

    [Theory]
    [InlineData("admin@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    public async Task OnlyOwnersUseResidentRoutes(string email)
    {
        var token = await Login(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/residents", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(token)).StatusCode);
    }

    [Fact]
    public async Task AnonymousRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/residents")).StatusCode);
}
