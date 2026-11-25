using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Administration;
using Xunit;

namespace SmartLiving.Tests.Auth;

/// <summary>
/// FE-01 session hardening: HttpOnly refresh cookie for browsers, immediate sign-out everywhere (password reset, account
/// lock, token theft), refresh rotation race, change-password brute force, forged tokens and production start-up guards.
/// </summary>
public sealed class AuthSessionSecurityTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string CookieName = "sl_refresh";
    private readonly HttpClient _client = factory.CreateClient();

    /// <summary>Like admin-web: HTTPS origin (Secure cookies are sent back) and a cookie jar.</summary>
    private HttpClient BrowserClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path,
        object? body = null, string? bearer = null, bool cookieMode = false, string? cookie = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        if (bearer is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        }
        if (cookieMode)
        {
            request.Headers.Add("X-Auth-Mode", "cookie");
        }
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");

    private static async Task<string> Code(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    private static string RefreshCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Single(v => v.StartsWith(CookieName + "=", StringComparison.Ordinal))
            : throw new InvalidOperationException("No refresh cookie was set.");

    private static string CookieValue(string setCookie) => setCookie[(CookieName.Length + 1)..setCookie.IndexOf(';', StringComparison.Ordinal)];

    private async Task<(string Access, string Refresh)> Login(string email, string password = DatabaseInitializer.DemoPassword)
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await Data(response);
        return (data.GetProperty("accessToken").GetString()!, data.GetProperty("refreshToken").GetString()!);
    }

    private async Task<HttpStatusCode> Me(string access) => (await _client.Get("/api/v1/auth/me", access)).StatusCode;

    /// <summary>Access tokens carry a second-precision iat: move past the second they were issued in.</summary>
    private void NextSecond() => factory.Clock.Advance(TimeSpan.FromSeconds(2));

    // ------------------------------------------------------------------ HttpOnly refresh cookie (browser clients)
    [Fact]
    public async Task BrowserLoginKeepsTheRefreshTokenOutOfReachOfScripts()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        using var browser = BrowserClient();

        using var login = await Send(browser, HttpMethod.Post, "/api/v1/auth/login",
            new { email, password = DatabaseInitializer.DemoPassword }, cookieMode: true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var data = await Data(login);
        Assert.Equal(JsonValueKind.Null, data.GetProperty("refreshToken").ValueKind);
        Assert.False(string.IsNullOrEmpty(data.GetProperty("accessToken").GetString()));
        var cookie = RefreshCookie(login).ToLowerInvariant();
        Assert.Contains("httponly", cookie, StringComparison.Ordinal);
        Assert.Contains("secure", cookie, StringComparison.Ordinal);
        Assert.Contains("samesite=strict", cookie, StringComparison.Ordinal);
        Assert.Contains("path=/api/v1/auth", cookie, StringComparison.Ordinal);
        Assert.True(login.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task BrowserRefreshRotatesTheCookieAndLogoutDropsIt()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        using var browser = BrowserClient();
        using var login = await Send(browser, HttpMethod.Post, "/api/v1/auth/login",
            new { email, password = DatabaseInitializer.DemoPassword }, cookieMode: true);
        var first = CookieValue(RefreshCookie(login));

        using var refreshed = await Send(browser, HttpMethod.Post, "/api/v1/auth/refresh", new { }, cookieMode: true);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var data = await Data(refreshed);
        Assert.Equal(JsonValueKind.Null, data.GetProperty("refreshToken").ValueKind);
        Assert.NotEqual(first, CookieValue(RefreshCookie(refreshed)));
        var access = data.GetProperty("accessToken").GetString()!;
        Assert.Equal(HttpStatusCode.OK, await Me(access));

        // Logout works from the cookie alone (the access token may already have expired) and deletes the cookie.
        using var logout = await Send(browser, HttpMethod.Post, "/api/v1/auth/logout", new { }, cookieMode: true);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Contains("expires=thu, 01 jan 1970", RefreshCookie(logout).ToLowerInvariant(), StringComparison.Ordinal);

        using var afterLogout = await Send(_client, HttpMethod.Post, "/api/v1/auth/refresh", new { refreshToken = (string?)null },
            cookieMode: true, cookie: $"{CookieName}={CookieValue(RefreshCookie(refreshed))}");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task TheCookieIsOnlyReadWhenTheClientAsksForCookieMode()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        using var browser = BrowserClient();
        using var login = await Send(browser, HttpMethod.Post, "/api/v1/auth/login",
            new { email, password = DatabaseInitializer.DemoPassword }, cookieMode: true);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // A cross-site form post carries the cookie but cannot add the custom header (CSRF).
        using var forged = await Send(browser, HttpMethod.Post, "/api/v1/auth/refresh", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
        Assert.Equal("INVALID_REFRESH_TOKEN", await Code(forged));
    }

    [Fact]
    public async Task MobileClientsStillReceiveTheRefreshTokenInTheBody()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        using var login = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });

        Assert.False(string.IsNullOrEmpty((await Data(login)).GetProperty("refreshToken").GetString()));
        Assert.False(login.Headers.TryGetValues("Set-Cookie", out _));
    }

    // ------------------------------------------------------------------ sign out everywhere, immediately
    [Fact]
    public async Task LockedAccountLosesItsAccessTokenAtOnce()
    {
        var (id, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (access, _) = await Login(email);
        // An owner endpoint that does not reload the account: only the token check can stop a locked owner here.
        Assert.Equal(HttpStatusCode.OK, (await _client.Get("/api/v1/rooms", access)).StatusCode);
        NextSecond();

        var (admin, _) = await Login("admin@smartliving.local");
        using var locked = await _client.Post($"/api/v1/admin/users/{id}/lock", new { reason = "Kiểm thử" }, admin);
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/rooms", access)).StatusCode);
    }

    [Fact]
    public async Task PasswordResetEndsAccessTokensOnEveryDevice()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (access, _) = await Login(email);
        NextSecond();

        await _client.Post("/api/v1/auth/password/forgot", new { email });
        var otp = factory.Emails.LastCode(email, OtpPurpose.PasswordReset);
        using var reset = await _client.Post("/api/v1/auth/password/reset",
            new { email, code = otp, newPassword = "NewSecret456", confirmPassword = "NewSecret456" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await Me(access));
        var (fresh, _) = await Login(email, "NewSecret456");
        Assert.Equal(HttpStatusCode.OK, await Me(fresh));
    }

    // ------------------------------------------------------------------ UC-04 / UC-05 confirmation notice
    [Fact]
    public async Task PasswordResetEmailsAConfirmationNotice()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Resident);
        await _client.Post("/api/v1/auth/password/forgot", new { email });
        var otp = factory.Emails.LastCode(email, OtpPurpose.PasswordReset);
        Assert.Empty(factory.Emails.PasswordNotices(email, 1, TimeSpan.Zero));   // requesting a code changes nothing yet

        using var reset = await _client.Post("/api/v1/auth/password/reset",
            new { email, code = otp, newPassword = "NewSecret456", confirmPassword = "NewSecret456" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal(["RESET"], factory.Emails.PasswordNotices(email, 1, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task PasswordChangeEmailsAConfirmationNoticeOnlyWhenItSucceeds()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (access, _) = await Login(email);
        using var wrong = await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = "NotMine123", newPassword = "Changed789", confirmPassword = "Changed789" }, access);
        Assert.Equal("INVALID_CURRENT_PASSWORD", await Code(wrong));

        using var right = await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = DatabaseInitializer.DemoPassword, newPassword = "Changed789", confirmPassword = "Changed789" }, access);
        Assert.Equal(HttpStatusCode.OK, right.StatusCode);
        Assert.Equal(["CHANGED"], factory.Emails.PasswordNotices(email, 1, TimeSpan.FromSeconds(10)));
        Thread.Sleep(200);   // nothing else (the failed attempt) arrives late
        Assert.Equal(["CHANGED"], factory.Emails.PasswordNotices(email, 2, TimeSpan.Zero));
    }

    [Fact]
    public async Task RefreshTokenReuseEndsTheThiefsAccessTokensToo()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (victimAccess, stolen) = await Login(email);
        NextSecond();

        using var thief = await _client.Post("/api/v1/auth/refresh", new { refreshToken = stolen });
        var thiefAccess = (await Data(thief)).GetProperty("accessToken").GetString()!;
        Assert.Equal(HttpStatusCode.OK, await Me(thiefAccess));
        NextSecond();

        using var reuse = await _client.Post("/api/v1/auth/refresh", new { refreshToken = stolen });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await Me(thiefAccess));
        Assert.Equal(HttpStatusCode.Unauthorized, await Me(victimAccess));
    }

    [Fact]
    public async Task TheSameRefreshTokenCannotBeRotatedTwiceConcurrently()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (_, refresh) = await Login(email);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refresh)));

        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var db1 = first.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var db2 = second.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var token1 = await db1.Set<RefreshToken>().SingleAsync(t => t.TokenHash == hash);
        var token2 = await db2.Set<RefreshToken>().SingleAsync(t => t.TokenHash == hash);

        token1.Revoke(DateTime.UtcNow, Guid.NewGuid());
        await db1.SaveChangesAsync();
        token2.Revoke(DateTime.UtcNow, Guid.NewGuid());
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }

    // ------------------------------------------------------------------ brute force with a stolen access token
    [Fact]
    public async Task GuessingTheCurrentPasswordLocksTheAccount()
    {
        var (_, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Owner);
        var (access, _) = await Login(email);
        for (var i = 0; i < 5; i++)
        {
            using var wrong = await _client.Put("/api/v1/auth/password/change",
                new { currentPassword = $"Guess{i}000", newPassword = "Changed789", confirmPassword = "Changed789" }, access);
            Assert.Equal("INVALID_CURRENT_PASSWORD", await Code(wrong));
        }

        using var right = await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = DatabaseInitializer.DemoPassword, newPassword = "Changed789", confirmPassword = "Changed789" }, access);
        Assert.Equal(HttpStatusCode.Forbidden, right.StatusCode);
        Assert.Equal("ACCOUNT_TEMPORARILY_LOCKED", await Code(right));
        using var login = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal("ACCOUNT_TEMPORARILY_LOCKED", await Code(login));
    }

    // ------------------------------------------------------------------ forged tokens
    [Fact]
    public async Task ForgedTokensAreRejected()
    {
        var (id, email) = await AdminTestHelpers.NewUser(factory.Services, UserRoles.Resident);
        var (access, _) = await Login(email);
        var parts = access.Split('.');

        static string B64(string json) => Base64UrlEncoder.Encode(json);
        var payload = Base64UrlEncoder.Decode(parts[1]);
        var unsigned = $"{B64("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{parts[1]}.";
        var elevated = $"{parts[0]}.{B64(payload.Replace("\"RESIDENT\"", "\"ADMIN\"", StringComparison.Ordinal))}.{parts[2]}";
        var otherKey = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("smartliving", "smartliving-clients",
            [new Claim("sub", id.ToString()), new Claim("jti", Guid.NewGuid().ToString("N")), new Claim("role", "ADMIN")],
            DateTime.UtcNow, DateTime.UtcNow.AddMinutes(5),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes("an-attacker-chosen-key-of-32-bytes!!")),
                SecurityAlgorithms.HmacSha256)));

        Assert.Equal(HttpStatusCode.OK, await Me(access));
        Assert.Equal(HttpStatusCode.Unauthorized, await Me(unsigned));
        Assert.Equal(HttpStatusCode.Unauthorized, await Me(elevated));
        Assert.Equal(HttpStatusCode.Unauthorized, await Me(otherKey));
    }

    // ------------------------------------------------------------------ secure defaults
    [Fact]
    public async Task HealthProbeStaysOpenUnderTheSecureByDefaultPolicy()
    {
        using var anonymous = factory.CreateDefaultClient();
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(new Uri("/health", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public void ProductionRefusesToStartWithDevelopmentSecrets()
    {
        static string StartupError(Action<IWebHostBuilder> configure)
        {
            using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Production");
                configure(b);
            });
            return Assert.ThrowsAny<Exception>(() => app.CreateClient()).ToString();
        }
        var strong = new string('s', 40);

        Assert.Contains("Jwt:Key", StartupError(_ => { }), StringComparison.Ordinal);
        Assert.Contains("Gateway:", StartupError(b => b.UseSetting("Jwt:Key", strong)), StringComparison.Ordinal);
        Assert.Contains("Email:Provider", StartupError(b =>
        {
            b.UseSetting("Jwt:Key", strong);
            b.UseSetting("Gateway:SharedSecret", strong);
        }), StringComparison.Ordinal);
    }
}
