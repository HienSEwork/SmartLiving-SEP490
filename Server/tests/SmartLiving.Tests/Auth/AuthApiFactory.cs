using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Api.Extensions;
using SmartLiving.Infrastructure;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Maps;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Tests.Auth;

/// <summary>Address lookup that reports the map service as unavailable.</summary>
public sealed class UnavailableAddressSearch : IAddressSearchClient
{
    public Task<MapAddressSearchResult> SearchAsync(string query, CancellationToken cancellationToken) =>
        Task.FromResult(new MapAddressSearchResult(false, []));
}

/// <summary>Core API on an in-memory SQLite database, with OTP emails captured and a controllable clock.</summary>
public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public const string GatewaySecret = "test-gateway-secret";

    public CapturingEmailSender Emails { get; } = new();

    /// <summary>Auth rate limit per IP; effectively unlimited unless a test checks the limiter.</summary>
    public int RequestsPerMinutePerIp { get; init; } = 100_000;

    /// <summary>Clients behave like SmartLiving.Gateway: every request carries the gateway secret.</summary>
    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", GatewaySecret);
    }
    public MutableTimeProvider Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("Auth:RequestsPerMinutePerIp", RequestsPerMinutePerIp.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Auth:SessionRequestsPerMinutePerIp", RequestsPerMinutePerIp.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Gateway:RequireGateway", "true");
        builder.UseSetting("Gateway:SharedSecret", GatewaySecret);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<SmartLivingDbContext>>();
            services.AddDbContext<SmartLivingDbContext>(o => o.UseSqlite(_connection));
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            // Tests never call the public geocoder; a test that needs addresses replaces this stub.
            services.RemoveAll<IAddressSearchClient>();
            services.AddSingleton<IAddressSearchClient>(new UnavailableAddressSearch());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}

public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentDictionary<string, List<(string Code, string Purpose)>> _sent = new(StringComparer.OrdinalIgnoreCase);

    public Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        var list = _sent.GetOrAdd(email, _ => []);
        lock (list)
        {
            list.Add((code, purpose));
        }
        return Task.CompletedTask;
    }

    private readonly ConcurrentDictionary<string, List<string>> _invitations = new(StringComparer.OrdinalIgnoreCase);

    public Task SendTechnicianInvitationAsync(string email, string technicianName, string ownerName, string link, DateTime expiresAt,
        CancellationToken cancellationToken)
    {
        var list = _invitations.GetOrAdd(email, _ => []);
        lock (list)
        {
            list.Add(link);
        }
        return Task.CompletedTask;
    }

    public int InvitationCount(string email) => _invitations.TryGetValue(email, out var list) ? list.Count : 0;

    /// <summary>The token of the latest invitation link sent to <paramref name="email"/>.</summary>
    public string LastInvitationToken(string email)
    {
        var list = _invitations[email];
        lock (list)
        {
            var link = list[^1];
            return Uri.UnescapeDataString(link[(link.IndexOf("token=", StringComparison.Ordinal) + "token=".Length)..]);
        }
    }

    public int Count(string email) => _sent.TryGetValue(email, out var list) ? list.Count : 0;

    public Task SendResidentAccountAsync(string email, string residentName, string ownerName, string signInLink,
        CancellationToken cancellationToken) => Task.CompletedTask;

    private readonly ConcurrentDictionary<string, List<string>> _passwordNotices = new(StringComparer.OrdinalIgnoreCase);

    public Task SendPasswordChangedAsync(string email, string fullName, string how, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        var list = _passwordNotices.GetOrAdd(email, _ => []);
        lock (list)
        {
            list.Add(how);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// The password notices (CHANGED / RESET) sent to <paramref name="email"/>, waiting up to <paramref name="wait"/> for
    /// <paramref name="expected"/> of them: they are emailed in the background after the change is saved.
    /// </summary>
    public IReadOnlyList<string> PasswordNotices(string email, int expected, TimeSpan wait)
    {
        var deadline = DateTime.UtcNow + wait;
        while (true)
        {
            var notices = _passwordNotices.TryGetValue(email, out var list) ? Snapshot(list) : [];
            if (notices.Count >= expected || DateTime.UtcNow > deadline)
            {
                return notices;
            }
            Thread.Sleep(20);
        }

        static List<string> Snapshot(List<string> list)
        {
            lock (list)
            {
                return [.. list];
            }
        }
    }

    /// <summary>
    /// The latest code of <paramref name="purpose"/> sent to <paramref name="email"/>. Password-reset and resent codes are
    /// emailed in the background (BR-06), so this waits a moment for the first one to arrive.
    /// </summary>
    public string LastCode(string email, string purpose)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            if (_sent.TryGetValue(email, out var list))
            {
                lock (list)
                {
                    var code = list.LastOrDefault(m => m.Purpose == purpose).Code;
                    if (code is not null)
                    {
                        return code;
                    }
                }
            }
            if (DateTime.UtcNow > deadline)
            {
                throw new InvalidOperationException($"No {purpose} code was sent to {email}.");
            }
            Thread.Sleep(20);
        }
    }
}

public sealed class MutableTimeProvider : TimeProvider
{
    private TimeSpan _offset;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;

    public void Advance(TimeSpan by) => _offset += by;
}

internal static class HttpTestExtensions
{
    public static Task<HttpResponseMessage> Post(this HttpClient client, string path, object body, string? bearer = null) =>
        client.Send(HttpMethod.Post, path, body, bearer);

    public static Task<HttpResponseMessage> Put(this HttpClient client, string path, object body, string? bearer = null) =>
        client.Send(HttpMethod.Put, path, body, bearer);

    public static Task<HttpResponseMessage> Get(this HttpClient client, string path, string? bearer = null) =>
        client.Send(HttpMethod.Get, path, null, bearer);

    public static Task<HttpResponseMessage> Delete(this HttpClient client, string path, string? bearer = null) =>
        client.Send(HttpMethod.Delete, path, null, bearer);

    private static async Task<HttpResponseMessage> Send(this HttpClient client, HttpMethod method, string path, object? body, string? bearer)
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
        return await client.SendAsync(request);
    }
}
