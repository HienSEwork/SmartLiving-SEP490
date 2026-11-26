using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.ServiceProvider;

/// <summary>FE-17: a new provider profile needs a one-time code from an administrator or a verified owner.</summary>
public sealed class ProviderInvitationTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? token = null, object? body = null)
    {
        using var request = new HttpRequestMessage(method, "/api/v1/" + path);
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null) request.Content = JsonContent.Create(body);
        return await _client.SendAsync(request);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");

    private async Task<string> Login(string email)
    {
        using var response = await Send(HttpMethod.Post, "auth/login", body: new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    private async Task<(string Token, Guid UserId)> NewUser(string role)
    {
        var email = $"{Guid.NewGuid():N}@example.com"; var id = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        db.Users.Add(new User(id, email, role + " user", null, role, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (await Login(email), id);
    }

    private async Task VerifiedMiniHouse(Guid ownerId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var house = new MiniHouse(Guid.NewGuid(), ownerId, $"House {Guid.NewGuid():N}", "1 Test Street", null, null, "Can Tho", 10m, 105m, DateTime.UtcNow);
        house.SubmitForVerification(DateTime.UtcNow);
        house.ApproveVerification(DatabaseInitializer.DemoIds.Admin, DateTime.UtcNow);
        db.Set<MiniHouse>().Add(house);
        await db.SaveChangesAsync();
    }

    private async Task<string> Code(string issuer)
    {
        using var response = await Send(HttpMethod.Post, "providers/invitations", issuer, new { note = "Tiệm giặt đầu hẻm" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("code").GetString()!;
    }

    private static object Profile(string? invitationCode, string name = "Invited laundry") => new
    {
        businessName = name, phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), address = "48 Tran Hung Dao",
        latitude = 10.03m, longitude = 105.77m, invitationCode
    };

    [Fact]
    public async Task ProfileNeedsAValidCodeThatWorksOnceAndRecordsTheInviter()
    {
        var admin = await Login("admin@smartliving.local");
        var code = await Code(admin);
        Assert.Matches("^[A-Z2-9]{8}$", code);
        var (provider, _) = await NewUser(UserRoles.Provider);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", provider, Profile(null))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", provider, Profile("ZZZZZZZZ"))).StatusCode);
        // Case and separators typed by the user are ignored.
        var typed = code[..4].ToLowerInvariant() + "-" + code[4..];
        var created = await Send(HttpMethod.Post, "providers/me", provider, Profile(typed));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await Data(created)).GetProperty("id").GetGuid();
        var (other, _) = await NewUser(UserRoles.Provider);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", other, Profile(code, "Copycat"))).StatusCode);

        var listed = (await Data(await Send(HttpMethod.Get, "providers/management", admin))).EnumerateArray().Single(p => p.GetProperty("id").GetGuid() == id);
        Assert.Equal(DatabaseInitializer.DemoIds.Admin, listed.GetProperty("invitedBy").GetGuid());
        Assert.False(string.IsNullOrEmpty(listed.GetProperty("invitedByName").GetString()));
        var mine = (await Data(await Send(HttpMethod.Get, "providers/invitations", admin))).EnumerateArray().Single(i => i.GetProperty("code").GetString() == code);
        Assert.Equal("Accepted", mine.GetProperty("status").GetString());
        Assert.Equal("Invited laundry", mine.GetProperty("usedByBusinessName").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "providers/invitations", provider)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "providers/invitations", provider, new { note = "x" })).StatusCode);
    }

    [Fact]
    public async Task ExpiredCodeIsRejected()
    {
        var admin = await Login("admin@smartliving.local");
        var code = await Code(admin);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var invitation = db.Set<ProviderInvitation>().Single(i => i.Code == code);
            db.Entry(invitation).Property(i => i.ExpiresAt).CurrentValue = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        var (provider, _) = await NewUser(UserRoles.Provider);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", provider, Profile(code))).StatusCode);
        var listed = (await Data(await Send(HttpMethod.Get, "providers/invitations", admin))).EnumerateArray().Single(i => i.GetProperty("code").GetString() == code);
        Assert.Equal("Expired", listed.GetProperty("status").GetString());
    }

    [Fact]
    public async Task OwnerNeedsAVerifiedMiniHouseAndIsLimitedPerMonth()
    {
        var (owner, ownerId) = await NewUser(UserRoles.Owner);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/invitations", owner, new { note = "x" })).StatusCode);
        await VerifiedMiniHouse(ownerId);
        for (var i = 0; i < 5; i++) await Code(owner);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/invitations", owner, new { note = "6th" })).StatusCode);
        Assert.Equal(5, (await Data(await Send(HttpMethod.Get, "providers/invitations", owner))).GetArrayLength());
    }

    [Fact]
    public async Task OwnerWhoseInvitedStationIsSuspendedCannotInviteAgain()
    {
        var admin = await Login("admin@smartliving.local");
        var (owner, ownerId) = await NewUser(UserRoles.Owner);
        await VerifiedMiniHouse(ownerId);
        var (provider, _) = await NewUser(UserRoles.Provider);
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", provider, Profile(await Code(owner))))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{id}/deactivate", admin, new { reason = "Trạm giả" })).StatusCode);
        using var refused = await Send(HttpMethod.Post, "providers/invitations", owner, new { note = "again" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("đình chỉ", await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
}
