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
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.Residents;

/// <summary>
/// FE-05: what stays and what changes when a resident leaves, comes back or cannot use their account (UC-21 … UC-24):
/// the room keeps a representative, the history is complete, and the account follows the tenancy.
/// </summary>
public sealed class ResidentHistoryAndAccountTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");
    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;
    private static string NewIdentity() => Random.Shared.NextInt64(100_000_000_000, 999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private async Task<HttpResponseMessage> SignIn(string email, string password) =>
        await _client.Post("/api/v1/auth/login", new { email, password });

    private async Task<string> Login(string email = "demo@smartliving.local")
    {
        using var response = await SignIn(email, DatabaseInitializer.DemoPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private Task<string> NewAccount(string role = UserRoles.Resident) => Db(async db =>
    {
        var email = NewEmail();
        db.Users.Add(new User(Guid.NewGuid(), email, "Người dùng thử", null, role, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return email;
    });

    private Task<Guid> Room(Guid? ownerId = null) => Db(async db =>
    {
        var house = new MiniHouse(Guid.NewGuid(), ownerId ?? DatabaseInitializer.DemoIds.Owner, $"Nhà trọ lịch sử {Guid.NewGuid():N}",
            "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ", null, null, DateTime.UtcNow);
        var room = new Room(Guid.NewGuid(), house.Id, "H101", 1, 22m, 3_000_000m, 3, DateTime.UtcNow);
        db.AddRange(house, room);
        await db.SaveChangesAsync();
        return room.Id;
    });

    private Task<HttpResponseMessage> Add(string token, Guid room, string email, string? identity = null, string checkIn = "2026-11-01", string name = "Nguyễn Thị Hồng") =>
        _client.Post("/api/v1/residents", new { fullName = name, identityNo = identity ?? NewIdentity(), accountEmail = email,
            roomId = room, checkInDate = checkIn }, token);

    private async Task<JsonElement> Added(string token, Guid room, string? email = null, string? identity = null, string checkIn = "2026-11-01")
    {
        using var response = await Add(token, room, email ?? NewEmail(), identity, checkIn);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Data(response);
    }

    private async Task<HttpResponseMessage> Delete(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private async Task<JsonElement> Detail(Guid id, string token) => await Data(await _client.Get($"/api/v1/residents/{id}", token));

    private async Task<List<string>> Events(Guid id, string token) =>
        (await Detail(id, token)).GetProperty("events").EnumerateArray().Select(e => e.GetProperty("action").GetString()!).ToList();

    private static Guid Id(JsonElement resident) => resident.GetProperty("id").GetGuid();

    /// <summary>Marks the resident's stay as lived and finished, as check-in and check-out would.</summary>
    private Task<int> LivedUntil(Guid residentId, DateOnly checkOut) => Db(async db =>
    {
        var stay = await db.Occupancies.SingleAsync(o => o.ResidentId == residentId);
        stay.CheckIn(stay.CheckInDate, DateTime.UtcNow);
        stay.CheckOut(checkOut, DateTime.UtcNow);
        (await db.Residents.SingleAsync(r => r.Id == residentId)).Deactivate(DateTime.UtcNow);
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task RemovingTheWaitingRepresentativeHandsTheRoomToARoommate()
    {
        var token = await Login();
        var room = await Room();
        var first = Id(await Added(token, room));
        var second = Id(await Added(token, room));
        Assert.True((await Detail(first, token)).GetProperty("stays")[0].GetProperty("isRepresentative").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/residents/{first}", token)).StatusCode);
        Assert.True((await Detail(second, token)).GetProperty("stays")[0].GetProperty("isRepresentative").GetBoolean());
    }

    [Fact]
    public async Task RemovingSomeoneStillWaitingTellsThemAndTheNextRepresentative()
    {
        var token = await Login();
        var room = await Room();
        string firstEmail = NewEmail(), secondEmail = NewEmail();
        var first = Id(await Added(token, room, firstEmail));
        await Added(token, room, secondEmail);
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/residents/{first}", token)).StatusCode);

        Task<List<string>> Told(string email) => Db(db =>
            (from n in db.Notifications join u in db.Users on n.UserId equals u.Id where u.Email == email select n.Title).ToListAsync());
        Assert.Contains("Đã huỷ xếp phòng H101", await Told(firstEmail));
        Assert.Contains("Bạn là người đại diện phòng H101", await Told(secondEmail));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CorrectingAMistypedSignInAlsoCorrectsTheSameContactEmail(bool sameContact)
    {
        var token = await Login();
        string mistyped = NewEmail(), right = NewEmail(), contact = sameContact ? mistyped : NewEmail();
        using var added = await _client.Post("/api/v1/residents", new { fullName = "Nguyễn Thị Hồng", identityNo = NewIdentity(), email = contact,
            accountEmail = mistyped, roomId = await Room(), checkInDate = "2026-11-01" }, token);
        var id = Id(await Data(added));
        using var reissued = await _client.Post($"/api/v1/residents/{id}/account/temporary-password", new { email = right }, token);
        Assert.Equal(HttpStatusCode.OK, reissued.StatusCode);
        var resident = (await Detail(id, token)).GetProperty("resident");
        Assert.Equal((right, sameContact ? right : contact), (resident.GetProperty("accountEmail").GetString(), resident.GetProperty("email").GetString()));
    }

    [Fact]
    public async Task ALinkRequestNobodyAnsweredEndsWithTheTenancy()
    {
        var token = await Login();
        var account = await NewAccount();
        var identity = NewIdentity();
        var room = await Room();
        var id = Id(await Added(token, room, account, identity));
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/residents/{id}", token)).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Detail(id, token)).GetProperty("resident").GetProperty("accountLinkStatus").ValueKind);

        // Coming back asks the account holder again, with a new notification.
        Assert.Equal("Pending", (await Added(token, room, account, identity)).GetProperty("accountLinkStatus").GetString());
        var notices = await Data(await _client.Get("/api/v1/notifications", await Login(account)));
        Assert.Equal(2, notices.EnumerateArray().Count(n => n.GetProperty("title").GetString() == "Yêu cầu liên kết tài khoản cư dân"));
    }

    [Fact]
    public async Task AFormerTenantCannotMoveBackInBeforeTheyMovedOut()
    {
        var token = await Login();
        var identity = NewIdentity();
        var email = NewEmail();
        var room = await Room();
        var id = Id(await Added(token, room, email, identity, "2026-09-01"));
        await LivedUntil(id, new DateOnly(2026, 11, 20));

        using var overlapping = await Add(token, room, email, identity, "2026-11-10");
        Assert.Equal(HttpStatusCode.BadRequest, overlapping.StatusCode);
        Assert.Equal("checkInDate", (await Body(overlapping)).GetProperty("field").GetString());

        var back = await Added(token, room, email, identity, "2026-11-20");
        Assert.Equal(id, Id(back));
        Assert.Equal(2, (await Detail(id, token)).GetProperty("stays").GetArrayLength());
    }

    [Fact]
    public async Task TheHistoryTellsTheWholeStoryOfAResident()
    {
        var token = await Login();
        var identity = NewIdentity();
        var email = NewEmail();
        var room = await Room();
        var id = Id(await Added(token, room, email, identity));
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/residents/{id}", token)).StatusCode);
        await Added(token, room, email, identity);

        // Newest first; the cancelled room assignment is gone from the stays, but not from the history.
        Assert.Equal(["RESIDENT_REPRESENTATIVE_GIVEN", "RESIDENT_RETURNED", "RESIDENT_REMOVED",
            "RESIDENT_ACCOUNT_ISSUED", "RESIDENT_REPRESENTATIVE_GIVEN", "RESIDENT_ADDED"], await Events(id, token));
        var removed = (await Detail(id, token)).GetProperty("events")[2];
        Assert.Contains("H101", removed.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrEmpty(removed.GetProperty("actorName").GetString()));
        Assert.NotEqual(default, removed.GetProperty("at").GetDateTime());
    }

    [Fact]
    public async Task AccountLinkAnswersAreKeptInTheHistory()
    {
        var token = await Login();
        var account = await NewAccount();
        var id = Id(await Added(token, await Room(), account));
        var holder = await Login(account);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/me/account-links/{id}/accept", new { }, holder)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/me/account-links/{id}", holder)).StatusCode);
        Assert.Equal(["RESIDENT_LINK_REMOVED", "RESIDENT_LINK_ACCEPTED", "RESIDENT_LINK_REQUESTED",
            "RESIDENT_REPRESENTATIVE_GIVEN", "RESIDENT_ADDED"], await Events(id, token));
    }

    [Fact]
    public async Task AnOwnerWhoUnlinksAnAccountTellsItsHolder()
    {
        var token = await Login();
        var account = await NewAccount();
        var identity = NewIdentity();
        var id = Id(await Added(token, await Room(), account, identity));
        var holder = await Login(account);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/me/account-links/{id}/accept", new { }, holder)).StatusCode);

        using var saved = await _client.Put($"/api/v1/residents/{id}", new { fullName = "Nguyễn Thị Hồng", identityNo = identity }, token);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var notices = await Data(await _client.Get("/api/v1/notifications", holder));
        Assert.Contains(notices.EnumerateArray(), n => n.GetProperty("title").GetString() == "Chủ trọ đã gỡ liên kết tài khoản");
        Assert.Equal("RESIDENT_LINK_REMOVED", (await Events(id, token))[0]);
    }

    [Fact]
    public async Task ALostTemporaryPasswordCanBeIssuedAgainWithACorrectedEmail()
    {
        var token = await Login();
        var wrongEmail = NewEmail();
        var added = await Added(token, await Room(), wrongEmail);
        var id = Id(added);
        Assert.True((await Detail(id, token)).GetProperty("resident").GetProperty("awaitingFirstSignIn").GetBoolean());
        var oldPassword = added.GetProperty("issuedAccount").GetProperty("temporaryPassword").GetString()!;

        var email = NewEmail();
        using var reissued = await _client.Post($"/api/v1/residents/{id}/account/temporary-password", new { email }, token);
        Assert.Equal(HttpStatusCode.OK, reissued.StatusCode);
        var issued = (await Data(reissued)).GetProperty("issuedAccount");
        Assert.Equal(email, issued.GetProperty("email").GetString());
        var password = issued.GetProperty("temporaryPassword").GetString()!;
        Assert.NotEqual(oldPassword, password);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignIn(wrongEmail, oldPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignIn(email, oldPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignIn(email, password)).StatusCode);
        Assert.Equal("RESIDENT_ACCOUNT_REISSUED", (await Events(id, token))[0]);

        // Without an email the sign-in stays the same; an email in use is refused.
        using var taken = await _client.Post($"/api/v1/residents/{id}/account/temporary-password", new { email = "demo@smartliving.local" }, token);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        using var again = await _client.Post($"/api/v1/residents/{id}/account/temporary-password", new { }, token);
        Assert.Equal(email, (await Data(again)).GetProperty("issuedAccount").GetProperty("email").GetString());
    }

    [Fact]
    public async Task AnOwnerCannotResetAPasswordTheResidentChose()
    {
        var token = await Login();
        var email = NewEmail();
        var added = await Added(token, await Room(), email);
        var temporary = added.GetProperty("issuedAccount").GetProperty("temporaryPassword").GetString()!;
        var limited = (await Data(await SignIn(email, temporary))).GetProperty("accessToken").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = temporary, newPassword = "MatKhauMoi2026", confirmPassword = "MatKhauMoi2026" }, limited)).StatusCode);

        using var refused = await _client.Post($"/api/v1/residents/{Id(added)}/account/temporary-password", new { }, token);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("ACCOUNT_ALREADY_IN_USE", await Code(refused));
        Assert.Equal(HttpStatusCode.OK, (await SignIn(email, "MatKhauMoi2026")).StatusCode);

        // Nor does another owner reach the account.
        var other = await Login(await NewAccount(UserRoles.Owner));
        using var foreign = await _client.Post($"/api/v1/residents/{Id(added)}/account/temporary-password", new { }, other);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
    }

    [Fact]
    public async Task AFormerTenantStillSignsInAndSeesWhereTheyLived()
    {
        var token = await Login();
        var account = await NewAccount();
        var id = Id(await Added(token, await Room(), account, checkIn: "2026-09-01"));
        var holder = await Login(account);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/me/account-links/{id}/accept", new { }, holder)).StatusCode);
        await LivedUntil(id, new DateOnly(2026, 11, 20));

        var home = await Data(await _client.Get("/api/v1/me/home", await Login(account)));
        Assert.Equal(JsonValueKind.Null, home.GetProperty("roomCode").ValueKind);
        Assert.Equal("H101", home.GetProperty("lastRoomCode").GetString());
        Assert.StartsWith("Nhà trọ lịch sử", home.GetProperty("lastMiniHouseName").GetString());
        Assert.Equal("2026-11-20", home.GetProperty("leftOn").GetString());
        // Reporting a problem needs a room they live in.
        Assert.Empty((await Data(await _client.Get("/api/v1/maintenance/requests/rooms", holder))).EnumerateArray());
    }

    [Fact]
    public async Task HomeShowsTheRoomTheResidentLivesInBeforeOneTheyWaitFor()
    {
        var token = await Login();
        var account = await NewAccount();
        var living = Id(await Added(token, await Room(), account));
        var holder = await Login(account);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/me/account-links/{living}/accept", new { }, holder)).StatusCode);
        await Db(async db =>
        {
            (await db.Occupancies.SingleAsync(o => o.ResidentId == living)).CheckIn(new DateOnly(2026, 11, 1), DateTime.UtcNow);
            var owner = new User(Guid.NewGuid(), NewEmail(), "Chủ trọ khác", null, UserRoles.Owner, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow);
            var house = new MiniHouse(Guid.NewGuid(), owner.Id, "Nhà khác", "1 Đường Khác", null, null, null, null, null, DateTime.UtcNow);
            var room = new Room(Guid.NewGuid(), house.Id, "K999", 1, 20m, 1_000_000m, 1, DateTime.UtcNow);
            var accountId = (await db.Users.SingleAsync(u => u.Email == account)).Id;
            var waiting = new Resident(Guid.NewGuid(), owner.Id, accountId, "Nguyễn Thị Hồng", NewIdentity(), null, null, null, DateTime.UtcNow);
            db.AddRange(owner, house, room, waiting, new Occupancy(Guid.NewGuid(), room.Id, waiting.Id, new DateOnly(2027, 1, 1), true, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });

        Assert.Equal("H101", (await Data(await _client.Get("/api/v1/me/home", holder))).GetProperty("roomCode").GetString());
    }

    [Fact]
    public async Task SearchTreatsWildcardsAsPlainText()
    {
        var token = await Login();
        await Added(token, await Room());
        Assert.Empty((await Data(await _client.Get("/api/v1/residents?search=%25_%25", token))).EnumerateArray());
    }
}
