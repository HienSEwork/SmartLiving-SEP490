using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Api.Features.Auth;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using Xunit;

namespace SmartLiving.Tests.Auth;

/// <summary>FE-01 security audit (BR-44) and the error body of 401 / 403 / 429 answered by the framework.</summary>
public sealed class AuthSecurityTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string Password = "Secret123";
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail() => $"audit{Guid.NewGuid():N}@example.com";

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    private async Task<Guid> RegisterAndVerify(string email)
    {
        var register = await _client.Post("/api/v1/auth/register", new
        {
            fullName = "Audit User", email, phone = "0901234567", password = Password, confirmPassword = Password,
        });
        var id = (await Body(register)).GetProperty("data").GetProperty("userId").GetGuid();
        var otp = factory.Emails.LastCode(email, OtpPurpose.EmailVerification);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/email/verify", new { email, code = otp })).StatusCode);
        return id;
    }

    private async Task<List<string>> AuditActions(Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        return await db.AuditLogs.Where(a => a.ActorUserId == userId).OrderBy(a => a.CreatedAt).Select(a => a.Action).ToListAsync();
    }

    // ------------------------------------------------------------------ audit log
    [Fact]
    public async Task AccountLifecycleIsAudited()
    {
        var email = NewEmail();
        var userId = await RegisterAndVerify(email);

        var login = await Body(await _client.Post("/api/v1/auth/login", new { email, password = Password }));
        var access = login.GetProperty("data").GetProperty("accessToken").GetString()!;
        var refresh = login.GetProperty("data").GetProperty("refreshToken").GetString()!;
        var rotated = await Body(await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh }));
        var newAccess = rotated.GetProperty("data").GetProperty("accessToken").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = Password, newPassword = "Changed789", confirmPassword = "Changed789" }, newAccess)).StatusCode);
        await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh });     // reuse of a rotated token
        Assert.NotEqual(access, newAccess);

        var actions = await AuditActions(userId);
        Assert.Equal(
            [AuthAuditAction.Register, AuthAuditAction.EmailVerified, AuthAuditAction.Login, AuthAuditAction.TokenRefresh,
             AuthAuditAction.PasswordChanged, AuthAuditAction.TokenReuseDetected],
            actions);
    }

    [Fact]
    public async Task FailedLoginsAndTheLockoutAreAudited()
    {
        var email = NewEmail();
        var userId = await RegisterAndVerify(email);
        for (var i = 0; i < 5; i++)
        {
            await _client.Post("/api/v1/auth/login", new { email, password = "Wrong1234" });
        }
        await _client.Post("/api/v1/auth/login", new { email, password = Password });     // refused during the lockout

        var actions = await AuditActions(userId);
        Assert.Equal(6, actions.Count(a => a == AuthAuditAction.LoginFailed));
        Assert.Single(actions, AuthAuditAction.AccountTemporarilyLocked);
        Assert.DoesNotContain(AuthAuditAction.Login, actions);
    }

    [Fact]
    public async Task UnknownEmailIsAuditedWithoutAnAccount()
    {
        var email = NewEmail();
        await _client.Post("/api/v1/auth/login", new { email, password = Password });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entry = await db.AuditLogs.SingleAsync(a => a.Detail == $"Email không tồn tại: {email}");
        Assert.Equal(AuthAuditAction.LoginFailed, entry.Action);
        Assert.Null(entry.ActorUserId);
    }

    [Fact]
    public async Task PasswordsAndCodesAreNeverWrittenToTheAuditLog()
    {
        var email = NewEmail();
        await RegisterAndVerify(email);
        await _client.Post("/api/v1/auth/login", new { email, password = "Wrong1234" });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var details = await db.AuditLogs.Where(a => a.Detail != null).Select(a => a.Detail!).ToListAsync();
        Assert.DoesNotContain(details, d => d.Contains(Password, StringComparison.Ordinal) || d.Contains("Wrong1234", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ error bodies
    [Fact]
    public async Task MissingTokenGetsTheStandardErrorBody()
    {
        var response = await _client.Get("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await Body(response);
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.Equal("UNAUTHORIZED", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task RevokedTokenSaysTheSessionExpired()
    {
        var login = await Body(await _client.Post("/api/v1/auth/login",
            new { email = "resident@smartliving.local", password = DatabaseInitializer.DemoPassword }));
        var access = login.GetProperty("data").GetProperty("accessToken").GetString()!;
        await _client.Post("/api/v1/auth/logout", new { refreshToken = (string?)null }, access);

        var response = await _client.Get("/api/v1/auth/me", access);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("hết hạn", (await Body(response)).GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WrongRoleGetsTheStandardErrorBody()
    {
        var login = await Body(await _client.Post("/api/v1/auth/login",
            new { email = "resident@smartliving.local", password = DatabaseInitializer.DemoPassword }));
        var access = login.GetProperty("data").GetProperty("accessToken").GetString()!;

        var response = await _client.Get("/api/v1/rooms", access);     // owners and administrators only
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("MSG10", (await Body(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task RateLimitGetsTheStandardErrorBody()
    {
        await using var limited = new AuthApiFactory { RequestsPerMinutePerIp = 2 };
        var client = limited.CreateClient();
        HttpResponseMessage response = null!;
        for (var i = 0; i < 3; i++)
        {
            response = await client.Post("/api/v1/auth/login", new { email = "nobody@example.com", password = Password });
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("TOO_MANY_REQUESTS", (await Body(response)).GetProperty("code").GetString());
        Assert.True(response.Headers.RetryAfter is not null);
    }
}
