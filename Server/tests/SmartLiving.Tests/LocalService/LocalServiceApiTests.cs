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

namespace SmartLiving.Tests.LocalServices;

public sealed class LocalServiceApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();
    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? token = null, object? body = null)
    {
        if (ServicePhotoTestHelper.SubmittedService(method, path) is { } submitted) await ServicePhotoTestHelper.EnsureAsync(factory.Services, submitted);
        using var request = new HttpRequestMessage(method, "/api/v1/" + path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("data");
    private async Task<string> Login(string email)
    {
        var response = await Send(HttpMethod.Post, "auth/login", body: new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }
    private async Task<(string Token, Guid UserId)> Owner()
    {
        var email = $"fe18-owner-{Guid.NewGuid():N}@example.com"; var id = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        db.Users.Add(new User(id, email, "Sponsor owner", null, UserRoles.Owner, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (await Login(email), id);
    }
    private async Task<(string Token, Guid UserId, Guid ProfileId)> Provider(bool approved = true, Guid? invitedBy = null)
    {
        var email = $"fe18-{Guid.NewGuid():N}@example.com";
        var userId = Guid.NewGuid(); var profileId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        db.Users.Add(new User(userId, email, "Provider", null, UserRoles.Provider,
            DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        // A distinct phone per provider: one number may back only one live business profile (FE-17).
        var phone = "09" + Random.Shared.Next(10_000_000, 99_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var profile = new SmartLiving.Domain.Entities.ServiceProvider(profileId, userId, "FE18 shop", phone, "Can Tho", 10m, 105m, DateTime.UtcNow);
        if (approved) profile.Review(true, null, DatabaseInitializer.DemoIds.Admin, DateTime.UtcNow);
        if (invitedBy is { } inviter) profile.SetInviter(inviter);
        db.ServiceProviders.Add(profile); await db.SaveChangesAsync();
        return (await Login(email), userId, profileId);
    }
    private async Task<Guid> Category(string admin)
    {
        var response = await Send(HttpMethod.Post, "local-services/categories", admin,
            new { code = "CAT_" + Guid.NewGuid().ToString("N"), name = "Laundry", sortOrder = 1, isActive = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Data(response)).GetProperty("id").GetGuid();
    }
    private static object Input(Guid categoryId, string name = "Same-day laundry", decimal? priceFrom = 10000,
        decimal? priceTo = 20000, decimal? latitude = null, decimal? longitude = null, string? imageUrl = null) =>
        new { categoryId, name, description = "Laundry service", priceFrom, priceTo, priceNote = "per kg", openingHours = "08:00-20:00", imageUrl, latitude, longitude };
    private async Task<Guid> Create(string provider, Guid category)
    {
        var response = await Send(HttpMethod.Post, "local-services", provider, Input(category));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Draft", (await Data(response)).GetProperty("publishStatus").GetString());
        return (await Data(response)).GetProperty("id").GetGuid();
    }
    private async Task Approve(string provider, string admin, Guid id)
    {
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/submit", provider)).StatusCode);
        var approved = await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = true });
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal("Unpublished", (await Data(approved)).GetProperty("publishStatus").GetString());
    }
    [Fact]
    public async Task LifecyclePersistsReviewNotificationsAndHidesUnpublishedOrModifiedServices()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider();
        var resident = await Login("resident@smartliving.local"); var category = await Category(admin);
        var id = await Create(provider.Token, category);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}", resident)).StatusCode);
        await Approve(provider.Token, admin, id);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true })).StatusCode);
        var detail = await Data(await Send(HttpMethod.Get, $"local-services/{id}", resident));
        Assert.Equal(10m, detail.GetProperty("latitude").GetDecimal());
        Assert.Equal(105m, detail.GetProperty("longitude").GetDecimal());
        Assert.Contains((await Data(await Send(HttpMethod.Get, "local-services", resident))).EnumerateArray(), s => s.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true })).StatusCode);
        // No-op update preserves approval. Material update must immediately hide the listing.
        var same = await Data(await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, Input(category)));
        Assert.Equal("Published", same.GetProperty("publishStatus").GetString());
        var modified = await Data(await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, Input(category, "Updated laundry")));
        Assert.Equal("Pending", modified.GetProperty("publishStatus").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}", resident)).StatusCode);
        Assert.DoesNotContain((await Data(await Send(HttpMethod.Get, "local-services", resident))).EnumerateArray(), s => s.GetProperty("id").GetGuid() == id);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entity = await db.LocalServices.FindAsync(id);
        Assert.Equal(DatabaseInitializer.DemoIds.Admin, entity!.ReviewedBy); Assert.NotNull(entity.ReviewedAt);
        Assert.Contains(await db.Set<AppNotification>().Where(n => n.ReferenceId == id).ToListAsync(), n => n.UserId == provider.UserId && n.ReferenceType == "LocalService");
    }
    [Fact]
    public async Task RejectionRequiresReasonAndProviderCanCorrectAndResubmit()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        var id = await Create(provider.Token, category);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/submit", provider.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, Input(category))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = false, reason = " " })).StatusCode);
        var rejected = await Data(await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = false, reason = "Bổ sung thông tin" }));
        Assert.Equal("Bổ sung thông tin", rejected.GetProperty("rejectReason").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, Input(category, "Corrected"))).StatusCode);
        await Approve(provider.Token, admin, id);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = true })).StatusCode);
    }
    [Fact]
    public async Task RolesAndOwnershipAreEnforced()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var other = await Provider();
        var resident = await Login("resident@smartliving.local"); var category = await Category(admin); var id = await Create(provider.Token, category);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "local-services/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "local-services", resident, Input(category))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "local-services/management", provider.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"local-services/{id}/review", provider.Token, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, "local-services/categories", provider.Token, new { code = "X", name = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Put, $"local-services/{id}", other.Token, Input(category))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Post, $"local-services/{id}/submit", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Post, $"local-services/{id}/publish", other.Token, new { published = true })).StatusCode);
        Assert.Empty((await Data(await Send(HttpMethod.Get, "local-services/me", other.Token))).EnumerateArray());
    }
    [Theory]
    [InlineData("negative")]
    [InlineData("reversed")]
    [InlineData("precision")]
    [InlineData("coordinate")]
    [InlineData("image")]
    [InlineData("name")]
    [InlineData("category")]
    public async Task InvalidInputDoesNotCreateListing(string invalid)
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        var body = invalid switch
        {
            "negative" => Input(category, priceTo: -1), "reversed" => Input(category, priceTo: 1),
            "precision" => Input(category, priceFrom: 1.001m), "coordinate" => Input(category, latitude: 100m),
            "image" => Input(category, imageUrl: "javascript:alert(1)"), "name" => Input(category, name: " "),
            _ => Input(Guid.NewGuid())
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", provider.Token, body)).StatusCode);
        Assert.Empty((await Data(await Send(HttpMethod.Get, "local-services/me", provider.Token))).EnumerateArray());
    }
    [Fact]
    public async Task CategoriesEnforceUniqueCodeAndRetainUsedCategories()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        var original = (await Data(await Send(HttpMethod.Get, "local-services/categories", admin))).EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == category);
        var code = original.GetProperty("code").GetString()!;
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "local-services/categories", admin, new { code = code.ToLowerInvariant(), name = "Duplicate", isActive = true })).StatusCode);
        var id = await Create(provider.Token, category); await Approve(provider.Token, admin, id);
        await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true });
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Delete, $"local-services/categories/{category}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"local-services/categories/{category}", admin, new { code, name = "Laundry", sortOrder = 1, isActive = false })).StatusCode);
        Assert.DoesNotContain((await Data(await Send(HttpMethod.Get, "local-services/categories", provider.Token))).EnumerateArray(), c => c.GetProperty("id").GetGuid() == category);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}", provider.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", provider.Token, Input(category, "Other"))).StatusCode);
        var unused = await Category(admin);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, $"local-services/categories/{unused}", admin)).StatusCode);
    }
    [Fact]
    public async Task ServiceMayBelongToSeveralCategories()
    {
        var admin = await Login("admin@smartliving.local"); var resident = await Login("resident@smartliving.local"); var provider = await Provider();
        var first = await Category(admin); var second = await Category(admin); var third = await Category(admin);
        object With(params Guid[] categoryIds) => new { categoryIds, name = "Laundry and groceries", priceFrom = 1000, priceTo = 2000 };
        static Guid[] Ids(JsonElement service) => service.GetProperty("categoryIds").EnumerateArray().Select(c => c.GetGuid()).Order().ToArray();
        async Task<bool> Found(Guid category) => (await Data(await Send(HttpMethod.Get, $"discovery/nearby?latitude=10&longitude=105&radiusMeters=500&categoryId={category}", resident)))
            .EnumerateArray().Any(s => s.GetProperty("providerId").GetGuid() == provider.ProfileId);

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", provider.Token, With())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", provider.Token, With(first, first))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", provider.Token, With(first, Guid.NewGuid()))).StatusCode);
        var created = await Data(await Send(HttpMethod.Post, "local-services", provider.Token, With(first, second)));
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal(new[] { first, second }.Order(), Ids(created));
        await Approve(provider.Token, admin, id);
        await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true });

        // Residents find it under each of its categories; a category in use cannot be deleted.
        Assert.True(await Found(first)); Assert.True(await Found(second)); Assert.False(await Found(third));
        Assert.Equal("Laundry, Laundry", (await Data(await Send(HttpMethod.Get, $"discovery/services/{id}", resident))).GetProperty("categoryName").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Delete, $"local-services/categories/{second}", admin)).StatusCode);

        // The same categories in another order change nothing; other ones, even without the main one, need a new review.
        Assert.Equal("Published", (await Data(await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, With(second, first)))).GetProperty("publishStatus").GetString());
        var changed = await Data(await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, With(second, third)));
        Assert.Equal("Pending", changed.GetProperty("publishStatus").GetString());
        var stored = Assert.Single((await Data(await Send(HttpMethod.Get, "local-services/me", provider.Token))).EnumerateArray());
        Assert.Equal(new[] { second, third }.Order(), Ids(stored));
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, $"local-services/categories/{first}", admin)).StatusCode);
    }
    [Fact]
    public async Task ProviderApprovalAndSuspensionGatePublishingWithoutRemovingHistory()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(false); var category = await Category(admin);
        // The business profile comes first: no service can be created before it is approved.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "local-services", provider.Token, Input(category))).StatusCode);
        await Send(HttpMethod.Put, "providers/me", provider.Token,
            new { businessName = "FE18 shop", phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), description = "Laundry" });
        await Send(HttpMethod.Post, "providers/me/submit", provider.Token);
        await Send(HttpMethod.Post, $"providers/{provider.ProfileId}/review", admin, new { approved = true });
        var id = await Create(provider.Token, category);
        // Editing the approved profile sends it back to review: services wait until it is approved again.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", provider.Token,
            new { businessName = "FE18 shop moved", phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), address = "Can Tho", latitude = 10m, longitude = 105m })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"local-services/{id}/submit", provider.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"providers/{provider.ProfileId}/review", admin, new { approved = true })).StatusCode);
        await Approve(provider.Token, admin, id);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true })).StatusCode);
        await Send(HttpMethod.Post, "providers/me/deactivate", provider.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, Input(category))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = false })).StatusCode);
        Assert.Single((await Data(await Send(HttpMethod.Get, "local-services/me", provider.Token))).EnumerateArray());
    }
    [Fact]
    public async Task DuplicateServiceNameWithinProviderIsRejected()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        await Create(provider.Token, category);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "local-services", provider.Token, Input(category, " SAME-DAY LAUNDRY "))).StatusCode);
    }
    [Fact]
    public async Task ListingMayUseItsOwnLocationAwayFromTheProvider()
    {
        // The provider is registered at (10, 105); a listing may be placed elsewhere, e.g. at the user's current location.
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        var far = await Send(HttpMethod.Post, "local-services", provider.Token, Input(category, "Own location", latitude: 10.05m, longitude: 105.02m));
        Assert.Equal(HttpStatusCode.Created, far.StatusCode);
        Assert.Equal(10.05m, (await Data(far)).GetProperty("latitude").GetDecimal());
    }
    [Fact]
    public async Task OneAccountOffersServicesInDifferentPlaces()
    {
        var admin = await Login("admin@smartliving.local"); var resident = await Login("resident@smartliving.local");
        var provider = await Provider(); var category = await Category(admin);
        using (var scope = factory.Services.CreateScope())
        {
            // An account without any place of its own, as new profiles are.
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var profile = (await db.ServiceProviders.FindAsync(provider.ProfileId))!;
            db.Entry(profile).Property(p => p.Address).CurrentValue = "";
            db.Entry(profile).Property(p => p.Latitude).CurrentValue = null;
            db.Entry(profile).Property(p => p.Longitude).CurrentValue = null;
            await db.SaveChangesAsync();
        }
        object At(string name, string? address, decimal? latitude, decimal? longitude) => new { categoryId = category, name, address, latitude, longitude };
        async Task<HttpStatusCode> Submit(object input) =>
            (await Send(HttpMethod.Post, $"local-services/{(await Data(await Send(HttpMethod.Post, "local-services", provider.Token, input))).GetProperty("id").GetGuid()}/submit", provider.Token)).StatusCode;
        Assert.Equal(HttpStatusCode.BadRequest, await Submit(At("Nowhere", null, null, null)));
        Assert.Equal(HttpStatusCode.BadRequest, await Submit(At("No address", null, 10.2m, 105.2m)));

        foreach (var (name, address, latitude, longitude) in new[] { ("Rice", "1 Ninh Kieu", 10.21m, 105.21m), ("Laundry", "2 Cai Rang", 10.31m, 105.31m) })
        {
            var id = (await Data(await Send(HttpMethod.Post, "local-services", provider.Token, At(name, address, latitude, longitude)))).GetProperty("id").GetGuid();
            await Approve(provider.Token, admin, id);
            await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true });
            var shown = await Data(await Send(HttpMethod.Get, $"discovery/services/{id}", resident));
            Assert.Equal(address, shown.GetProperty("address").GetString());
            Assert.Equal((double)latitude, shown.GetProperty("latitude").GetDouble());
        }
    }
    [Fact]
    public async Task ProviderCannotExceedTheActiveListingLimit()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        for (var i = 0; i < 20; i++)
            Assert.Equal(HttpStatusCode.Created, (await Send(HttpMethod.Post, "local-services", provider.Token, Input(category, $"Service {i}"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, "local-services", provider.Token, Input(category, "Service 21"))).StatusCode);
    }
    [Fact]
    public async Task AdministratorCannotApproveListingWhileProviderIsNotApproved()
    {
        var admin = await Login("admin@smartliving.local"); var provider = await Provider(); var category = await Category(admin);
        var id = await Create(provider.Token, category);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/submit", provider.Token)).StatusCode);
        // The provider edits a material field of the approved profile, which sends it back to review.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, "providers/me", provider.Token,
            new { businessName = "FE18 shop renamed", phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), address = "Can Tho", latitude = 10m, longitude = 105m })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = false, reason = "Chờ duyệt hồ sơ" })).StatusCode);
    }
    [Fact]
    public async Task ListingOfAProviderAnOwnerInvitedEarlierGoesStraightToTheAdministrators()
    {
        var admin = await Login("admin@smartliving.local"); var category = await Category(admin);
        var owner = await Owner(); var provider = await Provider(invitedBy: owner.UserId);
        var id = await Create(provider.Token, category);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, $"local-services/{id}/submit", provider.Token))).GetProperty("publishStatus").GetString());
        // Owners have no say over providers' listings: the old confirmation routes are gone.
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, "local-services/sponsored", owner.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Post, $"local-services/{id}/sponsor-review", owner.Token, new { approved = true })).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        Assert.DoesNotContain(await db.Set<AppNotification>().Where(n => n.ReferenceId == id).ToListAsync(), n => n.UserId == owner.UserId);
        Assert.Equal("Unpublished", (await Data(await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = true }))).GetProperty("publishStatus").GetString());
    }
    [Fact]
    public async Task ProviderInvitedByAnAdministratorGoesStraightToTheAdministrators()
    {
        var admin = await Login("admin@smartliving.local"); var category = await Category(admin);
        var provider = await Provider(invitedBy: DatabaseInitializer.DemoIds.Admin);
        var id = await Create(provider.Token, category);
        Assert.Equal("Pending", (await Data(await Send(HttpMethod.Post, $"local-services/{id}/submit", provider.Token))).GetProperty("publishStatus").GetString());
    }

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private async Task<HttpResponseMessage> UploadPhotos(string token, params byte[][] files)
    {
        using var form = new MultipartFormDataContent();
        for (var i = 0; i < files.Length; i++) form.Add(new ByteArrayContent(files[i]), "images", $"s{i}.png");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/local-services/photos") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> SubmitRaw(string token, Guid id)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/local-services/{id}/submit");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task EachServiceHasItsOwnPhotosAndNeedsOneBeforeReview()
    {
        var admin = await Login("admin@smartliving.local"); var resident = await Login("resident@smartliving.local");
        var provider = await Provider(); var other = await Provider(); var category = await Category(admin);
        object With(string name, params Guid[] photoIds) => new { categoryId = category, name, priceFrom = 1000, priceTo = 2000, photoIds };
        var id = (await Data(await Send(HttpMethod.Post, "local-services", provider.Token, With("Wash")))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await SubmitRaw(provider.Token, id)).StatusCode);

        // Limits and content checks.
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadPhotos(provider.Token, Png, Png, Png, Png, Png, Png)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadPhotos(provider.Token, "not an image"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadPhotos(resident, Png)).StatusCode);
        var uploaded = (await Data(await UploadPhotos(provider.Token, Png, Png, Png))).EnumerateArray().Select(p => p.GetProperty("id").GetGuid()).ToArray();
        Assert.Equal(3, uploaded.Length);

        // Another provider cannot use them, and one photo cannot serve two services.
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", other.Token, With("Stolen", uploaded[0]))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, With("Wash", uploaded[1], uploaded[0]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "local-services", provider.Token, With("Iron", uploaded[0]))).StatusCode);
        var second = await Send(HttpMethod.Post, "local-services", provider.Token, With("Iron", uploaded[2]));
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var listed = (await Data(await Send(HttpMethod.Get, $"local-services/{id}/photos", provider.Token))).EnumerateArray().Select(p => p.GetProperty("id").GetGuid()).ToArray();
        Assert.Equal([uploaded[1], uploaded[0]], listed);

        // Hidden from residents until the service is public; the administrator sees them to review.
        Assert.Equal(HttpStatusCode.OK, (await SubmitRaw(provider.Token, id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{id}/photos", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/photos/{uploaded[0]}", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"local-services/photos/{uploaded[0]}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{id}/publish", provider.Token, new { published = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"local-services/photos/{uploaded[0]}", resident)).StatusCode);

        // Saving without photo ids keeps them and stays public; changing the photos sends the service back to review.
        var same = await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, new { categoryId = category, name = "Wash", priceFrom = 1000, priceTo = 2000 });
        Assert.Equal("Published", (await Data(same)).GetProperty("publishStatus").GetString());
        var changed = await Send(HttpMethod.Put, $"local-services/{id}", provider.Token, With("Wash", uploaded[0]));
        Assert.Equal("Pending", (await Data(changed)).GetProperty("publishStatus").GetString());
        Assert.Equal(1, (await Data(await Send(HttpMethod.Get, $"local-services/{id}/photos", admin))).GetArrayLength());
    }
}
