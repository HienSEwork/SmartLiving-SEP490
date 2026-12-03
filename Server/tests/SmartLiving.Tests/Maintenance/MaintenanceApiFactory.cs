using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Api.Extensions;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Infrastructure.Zalo;
using SmartLiving.Tests.Auth;

namespace SmartLiving.Tests.Maintenance;

/// <summary>
/// Core API on an in-memory SQLite database with one Mini-House of the demo owner: room A101 occupied by the demo
/// resident, room A102 occupied by a second resident, and a Mini-House of another owner.
/// </summary>
public sealed class MaintenanceApiFactory : WebApplicationFactory<Program>
{
    public const string GatewaySecret = "test-gateway-secret";
    public const string Password = DatabaseInitializer.DemoPassword;

    public static readonly Guid MiniHouseId = Guid.Parse("33000000-0000-0000-0000-000000000001");
    public static readonly Guid RoomA101 = Guid.Parse("44000000-0000-0000-0000-000000000001");
    public static readonly Guid RoomA102 = Guid.Parse("44000000-0000-0000-0000-000000000002");
    public static readonly Guid OtherOwnerRoom = Guid.Parse("44000000-0000-0000-0000-000000000003");
    public const string OwnerEmail = "demo@smartliving.local";
    public const string ResidentEmail = "resident@smartliving.local";
    public const string Resident2Email = "resident2@maintenance.test";
    public const string OtherOwnerEmail = "owner2@maintenance.test";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SemaphoreSlim _seedLock = new(1, 1);
    private readonly Dictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);
    private bool _seeded;

    /// <summary>Emails (invitations, OTPs) are captured instead of being sent.</summary>
    public CapturingEmailSender Emails { get; } = new();

    /// <summary>Urgent Zalo alerts are captured instead of being sent.</summary>
    public CapturingZaloSender Zalo { get; } = new();

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", GatewaySecret);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("Auth:RequestsPerMinutePerIp", "100000");
        builder.UseSetting("Gateway:RequireGateway", "true");
        builder.UseSetting("Gateway:SharedSecret", GatewaySecret);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<SmartLivingDbContext>>();
            services.AddDbContext<SmartLivingDbContext>(o => o.UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteRowVersionModelCustomizer>());
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage, MemoryFileStorage>();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.RemoveAll<IZaloAlertSender>();
            services.AddSingleton<IZaloAlertSender>(Zalo);
        });
    }

    /// <summary>Creates the shared scenario once per factory.</summary>
    public async Task SeedAsync()
    {
        await _seedLock.WaitAsync();
        try
        {
            if (_seeded)
            {
                return;
            }
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var now = DateTime.UtcNow;
            var owner = DatabaseInitializer.DemoIds.Owner;
            var resident2User = new User(Guid.NewGuid(), Resident2Email, "Second Resident", null, UserRoles.Resident,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, now);
            var otherOwner = new User(Guid.NewGuid(), OtherOwnerEmail, "Other Owner", null, UserRoles.Owner,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, now);
            db.Users.AddRange(resident2User, otherOwner);

            var otherHouse = new MiniHouse(Guid.NewGuid(), otherOwner.Id, "Other House", "2 Other Street", null, null, "Can Tho", null, null, now);
            db.MiniHouses.AddRange(
                new MiniHouse(MiniHouseId, owner, "Riverside", "45 Duong 3/2", "Xuan Khanh", "Ninh Kieu", "Can Tho", 10.03m, 105.77m, now),
                otherHouse);
            db.Rooms.AddRange(
                new Room(RoomA101, MiniHouseId, "A101", 1, 25, 3_500_000, 3, now),
                new Room(RoomA102, MiniHouseId, "A102", 1, 20, 3_200_000, 2, now),
                new Room(OtherOwnerRoom, otherHouse.Id, "C101", 1, 16, 2_500_000, 2, now));

            var resident = new Resident(Guid.NewGuid(), owner, DatabaseInitializer.DemoIds.Resident, "Demo Resident", "093203000111", "0900000003", ResidentEmail, null, now);
            var resident2 = new Resident(Guid.NewGuid(), owner, resident2User.Id, "Second Resident", "089202000222", "0900000007", Resident2Email, null, now);
            db.Residents.AddRange(resident, resident2);
            var today = VietnamTime.DateOf(now);
            foreach (var occupancy in new[]
                     {
                         new Occupancy(Guid.NewGuid(), RoomA101, resident.Id, today, true, now),
                         new Occupancy(Guid.NewGuid(), RoomA102, resident2.Id, today, true, now),
                     })
            {
                db.Occupancies.Add(occupancy);
                db.Entry(occupancy).Property(o => o.Status).CurrentValue = OccupancyStatus.Active;
            }
            await db.SaveChangesAsync();
            _seeded = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    /// <summary>Inserts an active login with <paramref name="role"/> and returns its email.</summary>
    public async Task<string> CreateUserAsync(string role)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@maintenance.test";
        db.Users.Add(new User(Guid.NewGuid(), email, $"Test {role}", null, role, DatabaseInitializer.DemoPasswordHash,
            UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return email;
    }

    /// <summary>Access token of <paramref name="email"/> (cached; the demo password is used for every account).</summary>
    public async Task<string> TokenAsync(HttpClient client, string email)
    {
        if (_tokens.TryGetValue(email, out var cached))
        {
            return cached;
        }
        var response = await client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative), new { email, password = Password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("data").GetProperty("accessToken").GetString()!;
        _tokens[email] = token;
        return token;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            _seedLock.Dispose();
        }
    }
}

/// <summary>
/// SQLite cannot generate SQL Server <c>rowversion</c> values, so the NOT NULL RowVersion columns would reject inserts.
/// Here EF sends the value itself; the column stays a concurrency token.
/// </summary>
public sealed class SqliteRowVersionModelCustomizer(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties())
                     .Where(p => p.IsConcurrencyToken && p.ValueGenerated == ValueGenerated.OnAddOrUpdate))
        {
            property.ValueGenerated = ValueGenerated.Never;
        }
    }
}

/// <summary>Keeps uploads in memory so tests do not write to disk.</summary>
public sealed class MemoryFileStorage : IFileStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new(StringComparer.Ordinal);

    public async Task<string> StorePrivateAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        var path = $"private/test/{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        _files[path] = copy.ToArray();
        return path;
    }

    public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(_files.TryGetValue(storagePath, out var bytes) ? new MemoryStream(bytes, writable: false) : null);
}

internal static class MultipartExtensions
{
    /// <summary>
    /// Sends a multipart form with text <paramref name="fields"/> and <paramref name="images"/> files. Unless
    /// <paramref name="content"/> is given, every file is a minimal JPEG (valid signature).
    /// </summary>
    public static async Task<HttpResponseMessage> PostForm(this HttpClient client, string path, string bearer,
        IReadOnlyDictionary<string, string?> fields, int images = 0, string contentType = "image/jpeg", string fileName = "photo.jpg",
        byte[]? content = null)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
        {
            if (value is not null)
            {
                form.Add(new StringContent(value), name);
            }
        }
        for (var i = 0; i < images; i++)
        {
            var file = new ByteArrayContent(content ?? [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, (byte)i]);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "images", fileName);
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return await client.SendAsync(request);
    }
}

public sealed class CapturingZaloSender : IZaloAlertSender
{
    public ConcurrentQueue<string> Sent { get; } = new();

    public Task SendAsync(string text, CancellationToken cancellationToken)
    {
        Sent.Enqueue(text);
        return Task.CompletedTask;
    }
}
