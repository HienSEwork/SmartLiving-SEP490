using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.LocalServices;
using Xunit;

namespace SmartLiving.Tests.ServiceReviews;

public sealed class ServiceReviewApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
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

    private async Task<(string Token, Guid UserId)> NewUser(string role, string name)
    {
        var email = $"fe18-rv-{Guid.NewGuid():N}@example.com"; var id = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        db.Users.Add(new User(id, email, name, null, role, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (await Login(email), id);
    }

    /// <summary>A published listing of an approved provider.</summary>
    private async Task<(Guid ServiceId, string ProviderToken)> PublishedService()
    {
        var provider = await NewUser(UserRoles.Provider, "Shop owner");
        var serviceId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var phone = "09" + Random.Shared.Next(10_000_000, 99_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var profileId = Guid.NewGuid();
            var profile = new SmartLiving.Domain.Entities.ServiceProvider(profileId, provider.UserId, "Review shop", phone, "Can Tho", 10m, 105m, DateTime.UtcNow);
            profile.Review(true, null, DatabaseInitializer.DemoIds.Admin, DateTime.UtcNow);
            db.ServiceProviders.Add(profile);
            await db.SaveChangesAsync();
        }
        var admin = await Login("admin@smartliving.local");
        var category = await Send(HttpMethod.Post, "local-services/categories", admin,
            new { code = "REV_" + Guid.NewGuid().ToString("N"), name = "Laundry", sortOrder = 1, isActive = true });
        var categoryId = (await Data(category)).GetProperty("id").GetGuid();
        var created = await Send(HttpMethod.Post, "local-services", provider.Token,
            new { categoryId, name = "Same-day laundry", description = "d", priceFrom = 10000, priceTo = 20000, priceNote = "per kg", openingHours = "08:00-20:00", imageUrl = (string?)null, latitude = (decimal?)null, longitude = (decimal?)null });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        serviceId = (await Data(created)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{serviceId}/submit", provider.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{serviceId}/review", admin, new { approved = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"local-services/{serviceId}/publish", provider.Token, new { published = true })).StatusCode);
        return (serviceId, provider.Token);
    }

    /// <summary>Stores a contact made two hours ago, so the review wait has passed.</summary>
    private async Task OldContact(Guid serviceId, Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        db.ServiceContacts.Add(new ServiceContact(Guid.NewGuid(), serviceId, userId, ContactChannel.Call, DateTime.UtcNow.AddHours(-2)));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task ReviewNeedsAnOldEnoughContactAndIsEditedInPlace()
    {
        var (serviceId, _) = await PublishedService();
        var resident = await NewUser(UserRoles.Resident, "Nguyen Van An");
        var path = $"local-services/{serviceId}/reviews";
        // No contact at all.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 5, comment = "Tot" })).StatusCode);
        // A contact just now is not enough; the same tap twice stays one contact.
        var first = await Send(HttpMethod.Post, $"local-services/{serviceId}/contacts", resident.Token, new { channel = "Call" });
        var again = await Send(HttpMethod.Post, $"local-services/{serviceId}/contacts", resident.Token, new { channel = "Call" });
        Assert.Equal((await Data(first)).GetProperty("id").GetGuid(), (await Data(again)).GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"local-services/{serviceId}/contacts", resident.Token, new { channel = "Fax" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 5, comment = "Tot" })).StatusCode);

        await OldContact(serviceId, resident.UserId);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 6 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 4, comment = "Goi 0901234567 de giam gia" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 4, comment = "xem https://spam.example" })).StatusCode);
        var posted = await Data(await Send(HttpMethod.Post, path, resident.Token, new { rating = 5, comment = "Giat nhanh" }));
        Assert.Equal("An", posted.GetProperty("reviewerName").GetString());
        // Posting again edits the same review.
        var edited = await Data(await Send(HttpMethod.Post, path, resident.Token, new { rating = 3, comment = "Tam on" }));
        Assert.Equal(posted.GetProperty("id").GetGuid(), edited.GetProperty("id").GetGuid());
        var list = await Data(await Send(HttpMethod.Get, path, resident.Token));
        Assert.Equal(1, list.GetProperty("summary").GetProperty("count").GetInt32());
        Assert.Equal(JsonValueKind.Null, list.GetProperty("summary").GetProperty("average").ValueKind);
        Assert.Equal(3, list.GetProperty("items")[0].GetProperty("rating").GetInt32());
    }

    [Fact]
    public async Task ResidentSeesEditsAndWithdrawsOwnReviewAndCanPostAgain()
    {
        var (serviceId, providerToken) = await PublishedService();
        var resident = await NewUser(UserRoles.Resident, "Tran Thi Bich");
        var other = await NewUser(UserRoles.Resident, "Le Van Cuong");
        await OldContact(serviceId, resident.UserId);
        var path = $"local-services/{serviceId}/reviews";
        // Nothing yet: the form starts empty, and there is nothing to withdraw.
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, path + "/mine", resident.Token))).ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, path + "/mine", resident.Token)).StatusCode);

        var posted = await Data(await Send(HttpMethod.Post, path, resident.Token, new { rating = 4, comment = "Dung gio" }));
        var mine = await Data(await Send(HttpMethod.Get, path + "/mine", resident.Token));
        Assert.Equal(posted.GetProperty("id").GetGuid(), mine.GetProperty("id").GetGuid());
        Assert.Equal(4, mine.GetProperty("rating").GetInt32());
        // Another resident has no review of their own, and cannot withdraw this one.
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, path + "/mine", other.Token))).ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, path + "/mine", other.Token)).StatusCode);
        // The provider cannot use it either.
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Delete, path + "/mine", providerToken)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, path + "/mine", resident.Token)).StatusCode);
        var list = await Data(await Send(HttpMethod.Get, path, resident.Token));
        Assert.Equal(0, list.GetProperty("summary").GetProperty("count").GetInt32());
        Assert.Equal(JsonValueKind.Null, (await Data(await Send(HttpMethod.Get, path + "/mine", resident.Token))).ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, path + "/mine", resident.Token)).StatusCode);
        // A withdrawn review cannot be replied to.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"service-reviews/{posted.GetProperty("id").GetGuid()}/reply", providerToken, new { text = "Cam on" })).StatusCode);

        // Posting again brings the same review back.
        var again = await Data(await Send(HttpMethod.Post, path, resident.Token, new { rating = 5, comment = "Rat tot" }));
        Assert.Equal(posted.GetProperty("id").GetGuid(), again.GetProperty("id").GetGuid());
        Assert.Equal("Visible", again.GetProperty("status").GetString());
        Assert.Equal(1, (await Data(await Send(HttpMethod.Get, path, resident.Token))).GetProperty("summary").GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task AverageAppearsFromThreeVisibleReviews()
    {
        var (serviceId, _) = await PublishedService();
        var path = $"local-services/{serviceId}/reviews";
        foreach (var rating in new[] { 5, 4, 3 })
        {
            var resident = await NewUser(UserRoles.Resident, "Tran Van B");
            await OldContact(serviceId, resident.UserId);
            Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, path, resident.Token, new { rating })).StatusCode);
        }
        var viewer = await Login("resident@smartliving.local");
        var summary = (await Data(await Send(HttpMethod.Get, path, viewer))).GetProperty("summary");
        Assert.Equal(3, summary.GetProperty("count").GetInt32());
        Assert.Equal(4.0, summary.GetProperty("average").GetDouble());
    }

    [Fact]
    public async Task ProviderRepliesReportsAndAdminHidesReview()
    {
        var (serviceId, providerToken) = await PublishedService();
        var admin = await Login("admin@smartliving.local");
        var resident = await NewUser(UserRoles.Resident, "Le Van C");
        await OldContact(serviceId, resident.UserId);
        var review = await Data(await Send(HttpMethod.Post, $"local-services/{serviceId}/reviews", resident.Token, new { rating = 1, comment = "Te" }));
        var reviewId = review.GetProperty("id").GetGuid();

        // Only the provider that owns the service may answer or report; residents and other providers may not.
        var other = await NewUser(UserRoles.Provider, "Other shop");
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"service-reviews/{reviewId}/reply", resident.Token, new { text = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Post, $"service-reviews/{reviewId}/reply", other.Token, new { text = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"service-reviews/{reviewId}/reply", providerToken, new { text = " " })).StatusCode);
        var replied = await Data(await Send(HttpMethod.Post, $"service-reviews/{reviewId}/reply", providerToken, new { text = "Xin loi ban" }));
        Assert.Equal("Xin loi ban", replied.GetProperty("replyText").GetString());

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"service-reviews/{reviewId}/report", providerToken, new { reason = "" })).StatusCode);
        var reportResponse = await Send(HttpMethod.Post, $"service-reviews/{reviewId}/report", providerToken, new { reason = "Khach khong su dung dich vu" });
        Assert.Equal(HttpStatusCode.Created, reportResponse.StatusCode);
        var reportId = (await Data(reportResponse)).GetProperty("id").GetGuid();
        // One open report per review.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"service-reviews/{reviewId}/report", providerToken, new { reason = "Lan nua" })).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "service-reviews/reports", providerToken)).StatusCode);
        var queue = await Data(await Send(HttpMethod.Get, "service-reviews/reports", admin));
        Assert.Contains(queue.EnumerateArray(), r => r.GetProperty("id").GetGuid() == reportId);

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, $"service-reviews/reports/{reportId}/resolve", admin, new { hideReview = true, note = " " })).StatusCode);
        var resolved = await Data(await Send(HttpMethod.Post, $"service-reviews/reports/{reportId}/resolve", admin, new { hideReview = true, note = "Khong co lien he that" }));
        Assert.Equal("Upheld", resolved.GetProperty("status").GetString());
        Assert.Equal("Hidden", resolved.GetProperty("reviewStatus").GetString());
        Assert.Equal(DatabaseInitializer.DemoIds.Admin, resolved.GetProperty("resolvedBy").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"service-reviews/reports/{reportId}/resolve", admin, new { hideReview = false, note = "Lai" })).StatusCode);

        // A hidden review leaves the public list, cannot be answered or edited.
        var list = await Data(await Send(HttpMethod.Get, $"local-services/{serviceId}/reviews", resident.Token));
        Assert.Equal(0, list.GetProperty("summary").GetProperty("count").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"service-reviews/{reviewId}/reply", providerToken, new { text = "Them" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Post, $"local-services/{serviceId}/reviews", resident.Token, new { rating = 5 })).StatusCode);

        // The provider still sees the hidden review with the administrator's reason; nobody else does.
        var hidden = await Data(await Send(HttpMethod.Get, $"local-services/{serviceId}/reviews/hidden", providerToken));
        Assert.Equal(1, hidden.GetArrayLength());
        Assert.Equal("Khong co lien he that", hidden[0].GetProperty("reason").GetString());
        Assert.Equal(reviewId, hidden[0].GetProperty("review").GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"local-services/{serviceId}/reviews/hidden", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, $"local-services/{serviceId}/reviews/hidden", resident.Token)).StatusCode);

        // The administrator lists every review, filtered by status, and providers cannot.
        var all = await Data(await Send(HttpMethod.Get, $"service-reviews?serviceId={serviceId}", admin));
        Assert.Equal(1, all.GetArrayLength());
        Assert.Equal("Hidden", all[0].GetProperty("status").GetString());
        Assert.Equal(1, all[0].GetProperty("reportCount").GetInt32());
        Assert.Equal(0, (await Data(await Send(HttpMethod.Get, $"service-reviews?serviceId={serviceId}&status=Visible", admin))).GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Get, "service-reviews?status=Nope", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Get, "service-reviews", providerToken)).StatusCode);
    }

    [Fact]
    public async Task AdminCanKeepAReportedReview()
    {
        var (serviceId, providerToken) = await PublishedService();
        var admin = await Login("admin@smartliving.local");
        var resident = await NewUser(UserRoles.Resident, "Pham Van D");
        await OldContact(serviceId, resident.UserId);
        var reviewId = (await Data(await Send(HttpMethod.Post, $"local-services/{serviceId}/reviews", resident.Token, new { rating = 2 }))).GetProperty("id").GetGuid();
        var reportId = (await Data(await Send(HttpMethod.Post, $"service-reviews/{reviewId}/report", providerToken, new { reason = "Sai su that" }))).GetProperty("id").GetGuid();
        var resolved = await Data(await Send(HttpMethod.Post, $"service-reviews/reports/{reportId}/resolve", admin, new { hideReview = false, note = "Danh gia hop le" }));
        Assert.Equal("Dismissed", resolved.GetProperty("status").GetString());
        Assert.Equal("Visible", resolved.GetProperty("reviewStatus").GetString());
        var list = await Data(await Send(HttpMethod.Get, $"local-services/{serviceId}/reviews", resident.Token));
        Assert.Equal(1, list.GetProperty("summary").GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task OnlyResidentsContactAndReview()
    {
        var (serviceId, providerToken) = await PublishedService();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Post, $"local-services/{serviceId}/reviews", null, new { rating = 5 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"local-services/{serviceId}/reviews", providerToken, new { rating = 5 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Post, $"local-services/{serviceId}/contacts", providerToken, new { channel = "Call" })).StatusCode);
        var resident = await Login("resident@smartliving.local");
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Post, $"local-services/{Guid.NewGuid()}/contacts", resident, new { channel = "Call" })).StatusCode);
    }

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private async Task<HttpResponseMessage> Upload(Guid serviceId, string token, params (string Name, byte[] Bytes)[] files)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (name, bytes) in files) form.Add(new ByteArrayContent(bytes), "images", name);
        if (files.Length == 0) form.Add(new StringContent("true"), "clear");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/local-services/{serviceId}/reviews/images") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task ReviewPhotosAreCheckedByContentAndServedToSignedInUsers()
    {
        var (serviceId, _) = await PublishedService();
        var resident = await NewUser(UserRoles.Resident, "Vo Thi E");
        var path = $"local-services/{serviceId}/reviews";
        // A photo needs a review first.
        Assert.Equal(HttpStatusCode.Conflict, (await Upload(serviceId, resident.Token, ("a.png", Png))).StatusCode);
        await OldContact(serviceId, resident.UserId);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, path, resident.Token, new { rating = 5, comment = "Dep" })).StatusCode);
        // A document renamed to photo.png is refused, and so are more than 3 photos.
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(serviceId, resident.Token, ("photo.png", "not an image"u8.ToArray()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(serviceId, resident.Token, ("1.png", Png), ("2.png", Png), ("3.png", Png), ("4.png", Png))).StatusCode);
        var savedResponse = await Upload(serviceId, resident.Token, ("1.png", Png), ("2.png", Png));
        Assert.True(savedResponse.StatusCode == HttpStatusCode.OK, await savedResponse.Content.ReadAsStringAsync());
        var saved = await Data(savedResponse);
        Assert.Equal(2, saved.GetProperty("imageIds").GetArrayLength());
        // Any signed-in user sees the photo in the list and can open it.
        var viewer = await Login("resident@smartliving.local");
        var listed = (await Data(await Send(HttpMethod.Get, path, viewer))).GetProperty("items")[0];
        var imageId = listed.GetProperty("imageIds")[0].GetGuid();
        var image = await Send(HttpMethod.Get, $"service-reviews/images/{imageId}", viewer);
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, $"service-reviews/images/{imageId}")).StatusCode);
        // New photos replace the old ones; sending none removes them.
        var replaced = await Data(await Upload(serviceId, resident.Token, ("3.png", Png)));
        Assert.Equal(1, replaced.GetProperty("imageIds").GetArrayLength());
        Assert.NotEqual(imageId, replaced.GetProperty("imageIds")[0].GetGuid());
        Assert.Equal(0, (await Data(await Upload(serviceId, resident.Token))).GetProperty("imageIds").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await Upload(serviceId, await Login("provider@smartliving.local"), ("x.png", Png))).StatusCode);
    }
}
