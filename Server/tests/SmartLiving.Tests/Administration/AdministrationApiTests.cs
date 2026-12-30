using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Administration;

internal static class AdminTestHelpers
{
    public static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");

    public static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    /// <summary>Access and refresh token of <paramref name="email"/> (every seeded and test account uses the demo password).</summary>
    public static async Task<(string Access, string Refresh)> Login(HttpClient client, string email)
    {
        using var response = await client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await Data(response);
        return (data.GetProperty("accessToken").GetString()!, data.GetProperty("refreshToken").GetString()!);
    }

    /// <summary>Inserts an active account and returns its id and email.</summary>
    public static async Task<(Guid Id, string Email)> NewUser(IServiceProvider services, string role, string name = "Test User")
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var id = Guid.NewGuid();
        var email = $"{id:N}@admin.test";
        db.Users.Add(new User(id, email, name, null, role, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (id, email);
    }
}

/// <summary>FE-20 user management, lock / unlock, role change and audit log (UC-92, UC-93, UC-94, UC-96).</summary>
public sealed class AdministrationApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<string> Admin() => AdminTestHelpers.Login(_client, "admin@smartliving.local").ContinueWith(t => t.Result.Access);

    private Task<HttpResponseMessage> Lock(Guid id, string token, string? reason = "Vi phạm nội quy") =>
        _client.Post($"/api/v1/admin/users/{id}/lock", new { reason }, token);

    private Task<HttpResponseMessage> Unlock(Guid id, string token) =>
        _client.Post($"/api/v1/admin/users/{id}/unlock", new { }, token);

    private Task<HttpResponseMessage> ChangeRole(Guid id, string token, string role) =>
        _client.Put($"/api/v1/admin/users/{id}/role", new { role }, token);

    private async Task<JsonElement[]> AuditFor(Guid userId, string token, string action) =>
        (await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/audit-logs?action={action}&search={userId}", token)))
            .GetProperty("items").EnumerateArray().ToArray();

    [Fact]
    public async Task AdminSearchesUsersByTextRoleAndStatus()
    {
        var admin = await Admin();
        var marker = Guid.NewGuid().ToString("N")[..8];
        var (techId, _) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Technician, $"Thợ {marker}");

        var byName = await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/users?search={marker}", admin));
        Assert.Equal(techId, Assert.Single(byName.EnumerateArray()).GetProperty("id").GetGuid());

        var byEmail = await AdminTestHelpers.Data(await _client.Get("/api/v1/admin/users?search=resident@smartliving", admin));
        Assert.Contains(byEmail.EnumerateArray(), u => u.GetProperty("email").GetString() == "resident@smartliving.local");

        var technicians = await AdminTestHelpers.Data(await _client.Get("/api/v1/admin/users?role=technician", admin));
        Assert.All(technicians.EnumerateArray(), u => Assert.Equal("TECHNICIAN", u.GetProperty("role").GetString()));
        Assert.Contains(technicians.EnumerateArray(), u => u.GetProperty("id").GetGuid() == techId);

        var none = await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/users?search={marker}&status=LOCKED", admin));
        Assert.Empty(none.EnumerateArray());
    }

    [Fact]
    public async Task LockedAccountCannotLogInOrRefreshUntilUnlocked()
    {
        var admin = await Admin();
        var (id, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (_, refresh) = await AdminTestHelpers.Login(_client, email);

        using var locked = await Lock(id, admin, "  Nhiều lần nộp hồ sơ giả  ");
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        var data = await AdminTestHelpers.Data(locked);
        Assert.Equal("LOCKED", data.GetProperty("status").GetString());
        Assert.Equal("Nhiều lần nộp hồ sơ giả", data.GetProperty("lockReason").GetString());

        using var login = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
        Assert.Equal("ACCOUNT_LOCKED", await AdminTestHelpers.Code(login));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh })).StatusCode);

        using var again = await Lock(id, admin);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("USER_ALREADY_LOCKED", await AdminTestHelpers.Code(again));

        using var unlocked = await Unlock(id, admin);
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
        Assert.Equal("ACTIVE", (await AdminTestHelpers.Data(unlocked)).GetProperty("status").GetString());
        await AdminTestHelpers.Login(_client, email);

        using var notLocked = await Unlock(id, admin);
        Assert.Equal(HttpStatusCode.Conflict, notLocked.StatusCode);
        Assert.Equal("USER_NOT_LOCKED", await AdminTestHelpers.Code(notLocked));

        var lockAudit = Assert.Single(await AuditFor(id, admin, "USER_LOCKED"));
        Assert.Equal("admin@smartliving.local", lockAudit.GetProperty("actorEmail").GetString());
        Assert.Equal("Nhiều lần nộp hồ sơ giả", lockAudit.GetProperty("detail").GetString());
        Assert.Single(await AuditFor(id, admin, "USER_UNLOCKED"));
    }

    [Theory]
    [InlineData(null, "MSG02")]
    [InlineData("   ", "MSG02")]
    public async Task LockRequiresAReason(string? reason, string code)
    {
        var admin = await Admin();
        var (id, _) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Resident);
        using var response = await Lock(id, admin, reason);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await AdminTestHelpers.Code(response));
    }

    [Fact]
    public async Task LockOrUnlockOfUnknownUserIsNotFound()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.NotFound, (await Lock(Guid.NewGuid(), admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Unlock(Guid.NewGuid(), admin)).StatusCode);
    }

    [Fact]
    public async Task ChangingTheRoleSignsTheUserOutAndIsAudited()
    {
        var admin = await Admin();
        var (id, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Resident);
        var (_, refresh) = await AdminTestHelpers.Login(_client, email);

        using var changed = await ChangeRole(id, admin, "owner");
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal("OWNER", (await AdminTestHelpers.Data(changed)).GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh })).StatusCode);

        var (access, _) = await AdminTestHelpers.Login(_client, email);
        Assert.Equal("OWNER", (await AdminTestHelpers.Data(await _client.Get("/api/v1/auth/me", access))).GetProperty("role").GetString());

        Assert.Equal("RESIDENT -> OWNER", Assert.Single(await AuditFor(id, admin, "USER_ROLE_CHANGED")).GetProperty("detail").GetString());

        using var same = await ChangeRole(id, admin, "OWNER");
        Assert.Equal(HttpStatusCode.Conflict, same.StatusCode);
        Assert.Equal("ROLE_UNCHANGED", await AdminTestHelpers.Code(same));

        using var unknown = await ChangeRole(id, admin, "SUPERUSER");
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("role", (await AdminTestHelpers.Body(unknown)).GetProperty("field").GetString());
    }

    [Fact]
    public async Task AnOwnerWhoStillRunsAMiniHouseKeepsTheOwnerRole()
    {
        var admin = await Admin();
        var (id, _) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        Guid houseId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            houseId = Guid.NewGuid();
            db.MiniHouses.Add(new MiniHouse(houseId, id, $"Nhà trọ {houseId:N}", "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ",
                null, null, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }

        using var refused = await ChangeRole(id, admin, "RESIDENT");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("ROLE_HAS_LIVE_DATA", await AdminTestHelpers.Code(refused));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            (await db.MiniHouses.FindAsync(houseId))!.Deactivate(DateTime.UtcNow);
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await ChangeRole(id, admin, "RESIDENT")).StatusCode);
    }

    [Fact]
    public async Task AuditLogCanHideSessionRenewalsUnlessThatActionIsChosen()
    {
        var admin = await Admin();
        var (id, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (_, refresh) = await AdminTestHelpers.Login(_client, email);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh })).StatusCode);

        string[] Actions(System.Text.Json.JsonElement page) =>
            page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("action").GetString()!).ToArray();

        var all = await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/audit-logs?search={id}", admin));
        Assert.Contains("TOKEN_REFRESH", Actions(all));

        var hidden = await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/audit-logs?search={id}&hideSessionRefresh=true", admin));
        Assert.DoesNotContain("TOKEN_REFRESH", Actions(hidden));
        Assert.Equal(all.GetProperty("total").GetInt32() - 1, hidden.GetProperty("total").GetInt32());

        // Choosing the action explicitly still shows it.
        var chosen = await AdminTestHelpers.Data(await _client.Get(
            $"/api/v1/admin/audit-logs?search={id}&action=TOKEN_REFRESH&hideSessionRefresh=true", admin));
        Assert.Equal(["TOKEN_REFRESH"], Actions(chosen));
    }

    [Fact]
    public async Task AuditLogIsFilteredPagedAndValidated()
    {
        var admin = await Admin();
        var (id, _) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Resident);
        await Lock(id, admin);
        await Unlock(id, admin);
        await Lock(id, admin);

        var firstPage = await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/audit-logs?search={id}&pageSize=2", admin));
        Assert.Equal(3, firstPage.GetProperty("total").GetInt32());
        var items = firstPage.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal("USER_LOCKED", items[0].GetProperty("action").GetString()); // newest first
        Assert.True(items[0].GetProperty("createdAt").GetDateTime() >= items[1].GetProperty("createdAt").GetDateTime());

        var secondPage = await AdminTestHelpers.Data(await _client.Get($"/api/v1/admin/audit-logs?search={id}&pageSize=2&page=2", admin));
        Assert.Single(secondPage.GetProperty("items").EnumerateArray());

        var today = SmartLiving.Domain.Constants.VietnamTime.DateOf(DateTime.UtcNow);
        var future = await AdminTestHelpers.Data(await _client.Get(
            $"/api/v1/admin/audit-logs?search={id}&from={today.AddDays(1):yyyy-MM-dd}", admin));
        Assert.Equal(0, future.GetProperty("total").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.Get("/api/v1/admin/audit-logs?pageSize=0", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.Get("/api/v1/admin/audit-logs?pageSize=101", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.Get("/api/v1/admin/audit-logs?page=0", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.Get(
            $"/api/v1/admin/audit-logs?from={today:yyyy-MM-dd}&to={today.AddDays(-1):yyyy-MM-dd}", admin)).StatusCode);
    }

    [Theory]
    [InlineData("demo@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    public async Task OnlyAdministratorsCanUseAdministrationRoutes(string email)
    {
        var (token, _) = await AdminTestHelpers.Login(_client, email);
        var (id, _) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Resident);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/admin/users", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/admin/audit-logs", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Lock(id, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Unlock(id, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ChangeRole(id, token, "ADMIN")).StatusCode);
    }

    [Fact]
    public async Task AnonymousRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/admin/users")).StatusCode);
}

/// <summary>UC-93 / UC-94: the system always keeps an active administrator. Own database, so no other test adds admins.</summary>
public sealed class LastActiveAdminTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task LastActiveAdminCannotBeLockedOrDemotedUntilAnotherAdminExists()
    {
        var (admin, _) = await AdminTestHelpers.Login(_client, "admin@smartliving.local");
        var me = DatabaseInitializer.DemoIds.Admin;

        using var locked = await _client.Post($"/api/v1/admin/users/{me}/lock", new { reason = "test" }, admin);
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("LAST_ACTIVE_ADMIN", await AdminTestHelpers.Code(locked));

        using var demoted = await _client.Put($"/api/v1/admin/users/{me}/role", new { role = "OWNER" }, admin);
        Assert.Equal(HttpStatusCode.Conflict, demoted.StatusCode);
        Assert.Equal("LAST_ACTIVE_ADMIN", await AdminTestHelpers.Code(demoted));

        // Promote a second administrator; now the first one may be locked.
        var (secondId, _) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        Assert.Equal(HttpStatusCode.OK, (await _client.Put($"/api/v1/admin/users/{secondId}/role", new { role = "ADMIN" }, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/admin/users/{me}/lock", new { reason = "Bàn giao" }, admin)).StatusCode);
    }
}
