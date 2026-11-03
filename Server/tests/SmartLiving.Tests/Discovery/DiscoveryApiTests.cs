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
using Xunit;

namespace SmartLiving.Tests.Discovery;

public sealed class DiscoveryApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();
    private async Task<HttpResponseMessage> Get(string path, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/discovery/" + path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("data");
    private async Task<string> Login(string email = "resident@smartliving.local")
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }
    private async Task<(Guid Provider, Guid Category)> Setup(string providerStatus = ProviderStatus.Approved, bool activeCategory = true,
        decimal? latitude = 10m, decimal? longitude = 105m)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var userId = Guid.NewGuid(); var providerId = Guid.NewGuid(); var categoryId = Guid.NewGuid();
        db.Users.Add(new User(userId, $"discovery-{userId:N}@example.com", "Provider", null, UserRoles.Provider,
            DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        var provider = new SmartLiving.Domain.Entities.ServiceProvider(providerId, userId, "Tiệm giặt sạch", "0901234567", "Cần Thơ", latitude, longitude, DateTime.UtcNow);
        db.ServiceProviders.Add(provider); db.Entry(provider).Property(p => p.Status).CurrentValue = providerStatus;
        var category = new ServiceCategory(categoryId, $"CAT_{categoryId:N}", "Giặt ủi", null, 1);
        category.Update(category.Code, category.Name, null, 1, activeCategory); db.ServiceCategories.Add(category);
        await db.SaveChangesAsync(); return (providerId, categoryId);
    }
    private async Task<Guid> Listing((Guid Provider, Guid Category) context, string name = "Giặt chăn ga", string status = PublishStatus.Published,
        decimal? latitude = null, decimal? longitude = null, bool active = true)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var listing = new LocalService(Guid.NewGuid(), context.Provider, context.Category, name, "Nhận giặt sấy trong ngày", 15000, 25000, "08:00-20:00", DateTime.UtcNow);
        listing.UpdateDetails(context.Category, name, listing.Description, listing.PriceFrom, listing.PriceTo, "kg", listing.OpeningHours, null, latitude, longitude, DateTime.UtcNow);
        db.LocalServices.Add(listing); db.Entry(listing).Property(s => s.PublishStatus).CurrentValue = status;
        db.Entry(listing).Property(s => s.IsActive).CurrentValue = active;
        await db.SaveChangesAsync(); return listing.Id;
    }
    private static string Query(Guid category, string suffix = "") => $"nearby?latitude=10&longitude=105&radiusMeters=1000&categoryId={category}{suffix}";
    [Fact]
    public async Task SearchUsesActualCoordinatesAndSortsByDistanceWithinRadius()
    {
        var token = await Login(); var context = await Setup();
        var far = await Listing(context, "Far", latitude: 10.006m, longitude: 105m);
        var near = await Listing(context, "Near", latitude: 10.001m, longitude: 105m);
        var inherited = await Listing(context, "Inherited");
        var outside = await Listing(context, "Outside", latitude: 10.02m, longitude: 105m);
        var response = await Get(Query(context.Category), token); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await Data(response)).EnumerateArray().ToList();
        Assert.Equal(new[] { inherited, near, far }, items.Select(s => s.GetProperty("id").GetGuid()));
        Assert.InRange(items[1].GetProperty("distanceMeters").GetDouble(), 110, 112);
        Assert.DoesNotContain(items, s => s.GetProperty("id").GetGuid() == outside);
        var narrow = await Data(await Get(Query(context.Category).Replace("radiusMeters=1000", "radiusMeters=500", StringComparison.Ordinal), token));
        Assert.Equal(2, narrow.GetArrayLength());
    }
    [Fact]
    public async Task KeywordAndCategoryPreserveLocationAndRadius()
    {
        var token = await Login(); var context = await Setup(); var other = await Setup();
        var id = await Listing(context, "Giặt chăn ga"); await Listing(context, "Sửa quần áo");
        await Listing(context, "Giặt chăn ga xa", latitude: 11m, longitude: 105m); await Listing(other, "Giặt chăn ga khác");
        var items = (await Data(await Get(Query(context.Category, "&keyword=GIAT%20CHAN"), token))).EnumerateArray().ToList();
        Assert.Single(items); Assert.Equal(id, items[0].GetProperty("id").GetGuid());
        Assert.Empty((await Data(await Get(Query(context.Category, "&keyword=khongtimthay"), token))).EnumerateArray());
        Assert.Empty((await Data(await Get(Query(Guid.NewGuid()), token))).EnumerateArray());
    }
    [Theory]
    [InlineData("Draft")]
    [InlineData("Pending")]
    [InlineData("Rejected")]
    [InlineData("Unpublished")]
    public async Task UnpublishedListingsAreHiddenFromSearchAndGuessedDetails(string status)
    {
        var token = await Login(); var context = await Setup(); var id = await Listing(context, status: status);
        Assert.Empty((await Data(await Get(Query(context.Category), token))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{id}", token)).StatusCode);
    }
    [Theory]
    [InlineData("Draft")]
    [InlineData("Pending")]
    [InlineData("Rejected")]
    [InlineData("Suspended")]
    public async Task UnapprovedProvidersAreHidden(string status)
    {
        var token = await Login(); var context = await Setup(status); var id = await Listing(context);
        Assert.Empty((await Data(await Get(Query(context.Category), token))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{id}", token)).StatusCode);
    }
    [Fact]
    public async Task InactiveCategoriesAndListingsAreHidden()
    {
        var token = await Login(); var context = await Setup(activeCategory: false); var id = await Listing(context);
        Assert.Empty((await Data(await Get(Query(context.Category), token))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{id}", token)).StatusCode);
        var active = await Setup(); var inactiveId = await Listing(active, active: false);
        Assert.Empty((await Data(await Get(Query(active.Category), token))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{inactiveId}", token)).StatusCode);
    }
    [Fact]
    public async Task DetailsExposeRealContactAndRecheckVisibilityAfterSearch()
    {
        var token = await Login(); var context = await Setup(); var id = await Listing(context);
        var detail = await Data(await Get($"services/{id}", token));
        Assert.Equal("0901234567", detail.GetProperty("phone").GetString());
        Assert.Equal("Tiệm giặt sạch", detail.GetProperty("providerName").GetString());
        Assert.Equal("Giặt ủi", detail.GetProperty("categoryName").GetString());
        Assert.Equal(10, detail.GetProperty("latitude").GetDouble());
        Assert.Equal("SmartLiving", detail.GetProperty("source").GetString());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var entity = await db.LocalServices.FindAsync(id); entity!.SetPublished(false, DateTime.UtcNow); await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{Guid.NewGuid()}", token)).StatusCode);
    }
    [Fact]
    public async Task OwnCoordinatesOverrideProfileAndMissingLocationIsNotInvented()
    {
        var token = await Login(); var context = await Setup(latitude: 20m, longitude: 105m);
        var id = await Listing(context, latitude: 10m, longitude: 105m); await Listing(context, "Far inherited");
        var found = (await Data(await Get(Query(context.Category), token))).EnumerateArray().ToList();
        Assert.Single(found); Assert.Equal(id, found[0].GetProperty("id").GetGuid());
        var missing = await Setup(latitude: null, longitude: null); var missingId = await Listing(missing);
        Assert.Empty((await Data(await Get(Query(missing.Category), token))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"services/{missingId}", token)).StatusCode);
    }
    [Theory]
    [InlineData("")]
    [InlineData("?latitude=10")]
    [InlineData("?latitude=91&longitude=105")]
    [InlineData("?latitude=10&longitude=181")]
    [InlineData("?latitude=NaN&longitude=105")]
    [InlineData("?latitude=10&longitude=Infinity")]
    [InlineData("?latitude=10&longitude=105&radiusMeters=250")]
    [InlineData("?latitude=10&longitude=105&radiusMeters=0")]
    [InlineData("?latitude=10&longitude=105&categoryId=not-a-guid")]
    [InlineData("?latitude=10&longitude=105&categoryId=00000000-0000-0000-0000-000000000000")]
    public async Task InvalidQueryReturnsValidationError(string query)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Get("nearby" + query, await Login())).StatusCode);
    }
    [Fact]
    public async Task ExcessiveKeywordIsRejected()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Get($"nearby?latitude=10&longitude=105&keyword={new string('a', 101)}", await Login())).StatusCode);
    }
    [Fact]
    public async Task AuthenticationAndRolesAreEnforced()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get("nearby?latitude=10&longitude=105", null)).StatusCode);
        var provider = await Login("provider@smartliving.local");
        Assert.Equal(HttpStatusCode.Forbidden, (await Get("nearby?latitude=10&longitude=105", provider)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Get($"services/{Guid.NewGuid()}", provider)).StatusCode);
    }
}
