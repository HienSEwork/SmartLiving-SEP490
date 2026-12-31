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

namespace SmartLiving.Tests.ServiceProvider;

public sealed class ServiceProviderApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    // Every test gets its own phone number: one number may back only one live profile.
    private readonly string _phone = "09" + Random.Shared.Next(10_000_000, 99_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private object Profile(decimal? latitude = 16.05m, decimal? longitude = 108.20m, string name = "Laundry", string? phone = null) =>
        new { businessName = name, phone = phone ?? _phone, address = "48 Tran Hung Dao", latitude, longitude, description = "Test business", operatingHours = "08:00–20:00" };

    private async Task BackdateRejection(Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entity = (await db.ServiceProviders.FindAsync(id))!;
        db.Entry(entity).Property(p => p.ReviewedAt).CurrentValue = factory.Clock.GetUtcNow().UtcDateTime.AddHours(-1);
        await db.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? token = null, object? body = null)
    {
        // Creating a profile needs a one-time invitation code; these tests get a fresh one from the administrator.
        if (method == HttpMethod.Post && path == "providers/me" && body is not null)
        {
            var json = JsonSerializer.SerializeToNode(body)!.AsObject();
            if (!json.ContainsKey("invitationCode")) json["invitationCode"] = await NewInvitationCode();
            body = json;
        }
        using var request = new HttpRequestMessage(method, "/api/v1/" + path);
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null) request.Content = JsonContent.Create(body);
        return await _client.SendAsync(request);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");

    private async Task<string> NewInvitationCode()
    {
        using var response = await Send(HttpMethod.Post, "providers/invitations", await Login("admin@smartliving.local"), new { note = "test" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("code").GetString()!;
    }

    private async Task<string> Login(string email)
    {
        using var response = await Send(HttpMethod.Post, "auth/login", body: new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    private async Task<string> Provider()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        db.Users.Add(new User(Guid.NewGuid(), email, "Provider", null, UserRoles.Provider,
            DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return await Login(email);
    }

    [Fact]
    public async Task FullReviewWorkflowHidesServicesAndPreservesHistoryAndNotifications()
    {
        var token = await Provider();
        var admin = await Login("admin@smartliving.local");
        var resident = await Login("resident@smartliving.local");
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", token, Profile()))).GetProperty("id").GetGuid();
        var serviceId = Guid.NewGuid();
        Guid providerUser;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            providerUser = (await db.ServiceProviders.FindAsync(id))!.UserId;
            var category = new ServiceCategory(Guid.NewGuid(), $"cat-{Guid.NewGuid():N}", "Laundry", null, 1);
            db.ServiceCategories.Add(category);
            var listing = new LocalService(serviceId, id, category.Id, "Laundry service", "Test", 10000, null, "08:00–20:00", DateTime.UtcNow);
            db.LocalServices.Add(listing);
            db.Entry(listing).Property(p => p.PublishStatus).CurrentValue = PublishStatus.Published;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{serviceId}", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"providers/{id}/review", token, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = false, reason = " " })).StatusCode);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Get, "providers/me", token))).GetProperty("status").GetString());
        var rejected = await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = false, reason = "Bổ sung thông tin" });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Equal("Bổ sung thông tin", (await Data(rejected)).GetProperty("rejectReason").GetString());
        await BackdateRejection(id);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", token, Profile(name: "Corrected Laundry"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        var approved = await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = true });
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal("Approved", (await Data(approved)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"providers/{id}", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"local-services/{serviceId}", resident)).StatusCode);
        Assert.Contains((await Data(await Send(HttpMethod.Get, "local-services", resident))).EnumerateArray(), p => p.GetProperty("id").GetGuid() == serviceId);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/deactivate", token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{serviceId}", resident)).StatusCode);
        Assert.DoesNotContain((await Data(await Send(HttpMethod.Get, "local-services", resident))).EnumerateArray(), p => p.GetProperty("id").GetGuid() == serviceId);
        Assert.DoesNotContain((await Data(await Send(HttpMethod.Get, "providers", resident))).EnumerateArray(), p => p.GetProperty("id").GetGuid() == id);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            Assert.Equal(PublishStatus.Published, (await db.LocalServices.FindAsync(serviceId))!.PublishStatus);
            var provider = (await db.ServiceProviders.FindAsync(id))!;
            Assert.Equal(DatabaseInitializer.DemoIds.Admin, provider.ReviewedBy);
            Assert.NotNull(provider.ReviewedAt);
            var messages = await db.Set<AppNotification>().Where(n => n.ReferenceType == "ServiceProvider" && n.ReferenceId == id).ToListAsync();
            Assert.Equal(2, messages.Count(n => n.UserId == DatabaseInitializer.DemoIds.Admin));
            Assert.Equal(3, messages.Count(n => n.UserId == providerUser));
        }
        var ownMessages = await Send(HttpMethod.Get, "notifications", token);
        Assert.Equal(HttpStatusCode.OK, ownMessages.StatusCode);
    }

    [Fact]
    public async Task ApprovedProfileChangesHidePublishedServicesUntilReviewedAgain()
    {
        var token = await Provider();
        var admin = await Login("admin@smartliving.local");
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", token, Profile()))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", token, Profile(name: "Changed approved profile"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/{id}", token)).StatusCode);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Get, "providers/me", token))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task ProviderCanCreateReloadUpdateSubmitAndDeactivateOwnProfile()
    {
        var token = await Provider();
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, "providers/me", token))).ValueKind);
        var created = await Send(HttpMethod.Post, "providers/me", token, Profile());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await Data(created)).GetProperty("id").GetGuid();
        Assert.Equal("Draft", (await Data(await Send(HttpMethod.Get, "providers/me", token))).GetProperty("status").GetString());
        Assert.Equal("08:00–20:00", (await Data(await Send(HttpMethod.Get, "providers/me", token))).GetProperty("operatingHours").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me", token, Profile())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", token, Profile(name: "Updated Laundry"))).StatusCode);
        Assert.Equal("Updated Laundry", (await Data(await Send(HttpMethod.Get, "providers/me", token))).GetProperty("businessName").GetString());
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, "providers/me/submit", token))).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, "providers/me", token, Profile())).StatusCode);
        // Only an approved profile can be paused by its provider.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/deactivate", token)).StatusCode);
        using (var approve = factory.Services.CreateScope())
        {
            var db = approve.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            db.Entry((await db.ServiceProviders.FindAsync(id))!).Property(p => p.Status).CurrentValue = ProviderStatus.Approved;
            await db.SaveChangesAsync();
        }
        Assert.Equal("Inactive", (await Data(await Send(HttpMethod.Post, "providers/me/deactivate", token))).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/deactivate", token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        // Resuming an unchanged paused profile needs no new review.
        Assert.Equal("Approved", (await Data(await Send(HttpMethod.Post, "providers/me/resume", token))).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/resume", token)).StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>().ServiceProviders.AnyAsync(p => p.Id == id));
    }

    [Fact]
    public async Task NamePhoneAndDescriptionAreEnoughToBeApproved()
    {
        var token = await Provider(); var admin = await Login("admin@smartliving.local");
        var created = await Send(HttpMethod.Post, "providers/me", token, new { businessName = "Co Lan", phone = _phone });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await Data(created)).GetProperty("id").GetGuid();
        // The administrator needs to know what the account offers.
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", token, new { businessName = "Co Lan", phone = _phone, description = "Rice and laundry" })).StatusCode);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, "providers/me/submit", token))).GetProperty("status").GetString());
        Assert.Equal("Approved", (await Data(await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = true }))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task EditingAnOlderProfileKeepsTheLocationItsServicesStillUse()
    {
        var token = await Provider();
        await Send(HttpMethod.Post, "providers/me", token, Profile());
        var updated = await Data(await Send(HttpMethod.Put, "providers/me", token, new { businessName = "Renamed", phone = _phone, description = "Test business" }));
        Assert.Equal(16.05m, updated.GetProperty("latitude").GetDecimal());
        Assert.Equal("48 Tran Hung Dao", updated.GetProperty("address").GetString());
        Assert.Equal("08:00–20:00", updated.GetProperty("operatingHours").GetString());
    }

    [Theory]
    [InlineData(91, 108)]
    [InlineData(16, 181)]
    public async Task InvalidCoordinatesDoNotPersist(int latitude, int longitude)
    {
        var token = await Provider();
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", token, Profile(latitude, longitude))).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, "providers/me", token))).ValueKind);
    }

    [Fact]
    public async Task InvalidFieldsAndPartialCoordinatesAreRejected()
    {
        var token = await Provider();
        foreach (var body in new[] { Profile(name: " "), Profile(16, null),
            new { businessName = "Laundry", phone = "abcdefgh", address = "Address", latitude = (decimal?)16, longitude = (decimal?)108, description = "Test" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", token, body)).StatusCode);
    }

    [Theory]
    [InlineData("demo@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    [InlineData("admin@smartliving.local")]
    public async Task OtherRolesCannotManageOwnProviderProfile(string email)
    {
        var token = await Login(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "providers/me", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "providers/me", token, Profile())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Put, "providers/me", token, Profile())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "providers/me/deactivate", token)).StatusCode);
    }

    [Fact]
    public async Task OwnProfileIsolationAndPrivateVisibilityAreEnforced()
    {
        var first = await Provider();
        var second = await Provider();
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", first, Profile()))).GetProperty("id").GetGuid();
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, "providers/me", second))).ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Put, "providers/me", second, Profile())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/{id}", second)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"providers/{id}/deactivate", second)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "providers/me")).StatusCode);
        var admin = await Login("admin@smartliving.local");
        var management = await Send(HttpMethod.Get, "providers/management", admin);
        Assert.Equal(HttpStatusCode.OK, management.StatusCode);
        Assert.Contains((await Data(management)).EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "providers/management", second)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"providers/{id}/deactivate", admin, new { reason = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{id}/deactivate", admin, new { reason = "Địa chỉ không có thật" })).StatusCode);
        var suspended = await Data(await Send(HttpMethod.Get, "providers/me", first));
        Assert.Equal("Suspended", suspended.GetProperty("status").GetString());
        Assert.Equal("Địa chỉ không có thật", suspended.GetProperty("suspendReason").GetString());
        // A suspension can be lifted only by an administrator, never by the provider.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/resume", first)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/deactivate", first)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, "providers/me", first, Profile(name: "Try again"))).StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entity = (await db.ServiceProviders.FindAsync(id))!;
        Assert.Equal(DatabaseInitializer.DemoIds.Admin, entity.SuspendedBy); Assert.NotNull(entity.SuspendedAt);
        Assert.Contains(await db.Set<AppNotification>().Where(n => n.ReferenceId == id).ToListAsync(),
            n => n.UserId == entity.UserId && n.Content.Contains("Địa chỉ không có thật", StringComparison.Ordinal));
        // Only an administrator lifts a suspension; the profile goes back to draft and must be submitted again.
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"providers/{id}/reinstate", first)).StatusCode);
        Assert.Equal("Draft", (await Data(await Send(HttpMethod.Post, $"providers/{id}/reinstate", admin))).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"providers/{id}/reinstate", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/{id}", second)).StatusCode);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, "providers/me/submit", first))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task EditingAPausedProfileSendsItBackToReview()
    {
        var token = await Provider();
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", token, Profile()))).GetProperty("id").GetGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            db.Entry((await db.ServiceProviders.FindAsync(id))!).Property(p => p.Status).CurrentValue = ProviderStatus.Approved;
            await db.SaveChangesAsync();
        }
        Assert.Equal("Inactive", (await Data(await Send(HttpMethod.Post, "providers/me/deactivate", token))).GetProperty("status").GetString());
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Put, "providers/me", token, Profile(name: "Renamed while paused")))).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/resume", token)).StatusCode);
    }

    [Fact]
    public async Task OperatingHoursHaveStorageLimitAndMayBeCleared()
    {
        var token = await Provider();
        var invalid = new { businessName = "Laundry", phone = "0901234567", address = "Address", operatingHours = new string('x', 101) };
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "providers/me", token, invalid)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Send(HttpMethod.Post, "providers/me", token, Profile())).StatusCode);
        var updated = await Send(HttpMethod.Put, "providers/me", token, new { businessName = "Laundry", phone = "0901234567", address = "Address", operatingHours = " " });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, "providers/me", token))).GetProperty("operatingHours").ValueKind);
    }

    [Fact]
    public void OperatingHoursMigrationIsAdditiveAndEmbedded()
    {
        var script = Assert.Single(SqlMigrationRunner.LoadScripts(SqlMigrationRunner.MigrationKind), item => item.FileName == "V14_Provider_Operating_Hours.sql");
        Assert.Contains("ALTER TABLE [ServiceProviders] ADD [OperatingHours] nvarchar(100) NULL", script.Sql, StringComparison.Ordinal);
        Assert.DoesNotContain("DROP", script.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ApprovedMaterialEditRequiresReviewAndRejectedProfileCanResubmit()
    {
        var token = await Provider();
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", token, Profile()))).GetProperty("id").GetGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var entity = await db.ServiceProviders.FindAsync(id);
            db.Entry(entity!).Property(p => p.Status).CurrentValue = ProviderStatus.Approved;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"providers/{id}", token)).StatusCode);
        Assert.Equal("Approved", (await Data(await Send(HttpMethod.Put, "providers/me", token, Profile()))).GetProperty("status").GetString());
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Put, "providers/me", token, Profile(name: "Changed")))).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/{id}", token)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var entity = await db.ServiceProviders.FindAsync(id);
            db.Entry(entity!).Property(p => p.Status).CurrentValue = ProviderStatus.Rejected;
            db.Entry(entity!).Property(p => p.RejectReason).CurrentValue = "Missing information";
            await db.SaveChangesAsync();
        }
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, "providers/me/submit", token))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task PhoneAlreadyUsedByAnotherLiveProfileCannotBeSubmittedOrApproved()
    {
        var first = await Provider(); var second = await Provider(); var admin = await Login("admin@smartliving.local");
        Assert.Equal(HttpStatusCode.Created, (await Send(HttpMethod.Post, "providers/me", first, Profile())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/submit", first)).StatusCode);
        // Same number written differently: +84, spaces and dashes are normalised away.
        var spaced = "+84 " + _phone[1..4] + "-" + _phone[4..7] + "-" + _phone[7..];
        var secondId = (await Data(await Send(HttpMethod.Post, "providers/me", second, Profile(name: "Copycat", phone: spaced)))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/submit", second)).StatusCode);
        Assert.Equal("Draft", (await Data(await Send(HttpMethod.Get, "providers/me", second))).GetProperty("status").GetString());
        var firstId = (await Data(await Send(HttpMethod.Get, "providers/me", first))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{firstId}/review", admin, new { approved = true })).StatusCode);
        // A profile that reached review before the check existed is still not approved once the number is taken.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var entity = (await db.ServiceProviders.FindAsync(secondId))!;
            db.Entry(entity).Property(p => p.Status).CurrentValue = ProviderStatus.Pending;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"providers/{secondId}/review", admin, new { approved = true })).StatusCode);
    }

    [Theory]
    [InlineData(35.68, 139.69)]
    [InlineData(1.29, 103.85)]
    public async Task PinOutsideVietnamIsRejected(double latitude, double longitude)
    {
        var token = await Provider();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Send(HttpMethod.Post, "providers/me", token, Profile((decimal)latitude, (decimal)longitude))).StatusCode);
    }

    [Fact]
    public async Task RejectedProfileMustBeEditedAndWaitBeforeResubmitting()
    {
        var token = await Provider(); var admin = await Login("admin@smartliving.local");
        var id = (await Data(await Send(HttpMethod.Post, "providers/me", token, Profile()))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = false, reason = "Sai địa chỉ" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", token, Profile(name: "Corrected"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        await BackdateRejection(id);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, "providers/me/submit", token))).GetProperty("status").GetString());
    }

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private async Task<HttpResponseMessage> UploadPhotos(string token, string kind, params byte[][] files)
    {
        using var form = new MultipartFormDataContent { { new StringContent(kind), "kind" } };
        for (var i = 0; i < files.Length; i++) form.Add(new ByteArrayContent(files[i]), "images", $"p{i}.png");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/providers/me/photos") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task PhotosOfOlderProfilesStayPrivateUntilApproved()
    {
        var token = await Provider(); var admin = await Login("admin@smartliving.local");
        var saved = await Send(HttpMethod.Post, "providers/me", token, Profile());
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        var id = (await Data(saved)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await UploadPhotos(token, "Storefront", Png)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await UploadPhotos(token, "Closeup", Png)).StatusCode);
        // Limits and content checks.
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadPhotos(token, "Closeup", Png, Png, Png, Png, Png)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadPhotos(token, "Closeup", "not an image"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadPhotos(token, "Banner", Png)).StatusCode);
        var photos = await Data(await UploadPhotos(token, "Closeup", Png, Png));
        Assert.Equal(3, photos.GetArrayLength());
        Assert.Equal("Storefront", photos[0].GetProperty("kind").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, "providers/me/submit", token)).StatusCode);
        // While pending the photos cannot be changed, and a resident cannot see them yet.
        Assert.Equal(HttpStatusCode.Conflict, (await UploadPhotos(token, "Closeup", Png, Png)).StatusCode);
        var photoId = photos[0].GetProperty("id").GetGuid();
        var resident = await Login("resident@smartliving.local");
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/photos/{photoId}", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"providers/{id}/photos", resident)).StatusCode);
        // The administrator reviews with the photos in front of them; once approved residents see them too.
        Assert.Equal(3, (await Data(await Send(HttpMethod.Get, $"providers/{id}/photos", admin))).GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"providers/photos/{photoId}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{id}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(3, (await Data(await Send(HttpMethod.Get, $"providers/{id}/photos", resident))).GetArrayLength());
    }
}
