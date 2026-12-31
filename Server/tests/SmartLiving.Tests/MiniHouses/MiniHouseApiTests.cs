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

namespace SmartLiving.Tests.MiniHouses;

/// <summary>FE-03 Mini-House CRUD, data scope, legal documents and verification submission.</summary>
public sealed class MiniHouseApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string> Code(HttpResponseMessage response) =>
        (await Body(response)).GetProperty("code").GetString()!;

    private async Task<string> Login(string email = "demo@smartliving.local")
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Body(response)).GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    private static string UniqueName(string prefix = "House") => $"{prefix} {Guid.NewGuid():N}";

    private Task<HttpResponseMessage> Create(string token, string? name = null, decimal? latitude = 10.0299m) =>
        _client.Post("/api/v1/minihouses", new { name = name ?? UniqueName(), address = " 56 Nguyen Thi Minh Khai ",
            ward = "Xuan Khanh", district = "Ninh Kieu", city = "Can Tho", latitude, longitude = 105.7706m,
            description = "Test house" }, token);

    private async Task<Guid> NewHouse(string token, string? name = null)
    {
        using var response = await Create(token, name);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Body(response)).GetProperty("data").GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> Update(Guid id, string token, string name) =>
        _client.Put($"/api/v1/minihouses/{id}", new { name, address = "99 Tran Hung Dao", city = "Can Tho" }, token);

    private Task<HttpResponseMessage> AddDocument(Guid id, string token, string kind = "Ownership") =>
        _client.Post($"/api/v1/minihouses/{id}/documents/json", new { kind, fileUrl = "https://files.example.com/so-do.pdf" }, token);

    private async Task<HttpResponseMessage> Delete(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private async Task<string> OtherOwnerToken()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            db.Users.Add(new User(Guid.NewGuid(), email, "Other owner", null, UserRoles.Owner,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }
        return await Login(email);
    }

    [Fact]
    public async Task UploadRejectsAFileThatIsNotAPdfOrAnImage()
    {
        // BR-08: the type comes from the content, so an executable renamed to .pdf with a PDF content type is refused.
        var token = await Login();
        var id = await NewHouse(token);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Ownership"), "kind");
        var file = new ByteArrayContent("MZ\u0090\0\u0003\0\0\0 not really a pdf"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "so-do.pdf");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/minihouses/{id}/documents") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_FILE_TYPE", await Code(response));
        var docs = (await Body(await _client.Get($"/api/v1/minihouses/{id}/documents", token))).GetProperty("data");
        Assert.Equal(0, docs.GetArrayLength());
    }

    [Fact]
    public async Task ADocumentIsStoredAndServedAsWhatItReallyIs()
    {
        // A real PNG named so-do.html must come back as an image, never as a web page; a forged PDF is refused.
        var token = await Login();
        var id = await NewHouse(token);
        using var forged = await UploadDocument(token, id, SampleFiles.ForgedPdf, "so-do.pdf", "application/pdf");
        Assert.Equal("INVALID_FILE_TYPE", await Code(forged));

        using var uploaded = await UploadDocument(token, id, SampleFiles.Png, "so-do.html", "text/html");
        Assert.True(uploaded.IsSuccessStatusCode, await uploaded.Content.ReadAsStringAsync());
        var document = (await Body(uploaded)).GetProperty("data").GetProperty("id").GetGuid();
        using var file = await _client.Get($"/api/v1/minihouses/{id}/documents/{document}/file", token);
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(SampleFiles.Png, await file.Content.ReadAsByteArrayAsync());
    }

    private async Task<HttpResponseMessage> UploadDocument(string token, Guid house, byte[] bytes, string name, string type)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Ownership"), "kind");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        form.Add(file, "file", name);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/minihouses/{house}/documents") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task OwnerCanCreateReadUpdateAndDeactivateMiniHouse()
    {
        var token = await Login();
        var name = UniqueName();
        var id = await NewHouse(token, $"  {name}  ");

        // The owner reads the detail; values are trimmed and the house starts as an active draft.
        var detail = (await Body(await _client.Get($"/api/v1/minihouses/{id}", token))).GetProperty("data");
        Assert.Equal(name, detail.GetProperty("name").GetString());
        Assert.Equal("56 Nguyen Thi Minh Khai", detail.GetProperty("address").GetString());
        Assert.Equal("Draft", detail.GetProperty("verificationStatus").GetString());
        Assert.Equal("Active", detail.GetProperty("status").GetString());
        Assert.Equal(0, detail.GetProperty("roomCount").GetInt32());

        using var updated = await Update(id, token, $"{name} v2");
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal($"{name} v2", (await Body(updated)).GetProperty("data").GetProperty("name").GetString());

        var mine = (await Body(await _client.Get("/api/v1/minihouses?myHouses=true", token))).GetProperty("data");
        Assert.Contains(mine.EnumerateArray(), h => h.GetProperty("id").GetGuid() == id);

        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/minihouses/{id}", token)).StatusCode);
        var after = (await Body(await _client.Get($"/api/v1/minihouses/{id}", token))).GetProperty("data");
        Assert.Equal("Inactive", after.GetProperty("status").GetString());

        var activeOnly = (await Body(await _client.Get("/api/v1/minihouses?status=Active", token))).GetProperty("data");
        Assert.DoesNotContain(activeOnly.EnumerateArray(), h => h.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task ListFiltersBySearchAndCity()
    {
        var token = await Login();
        var marker = Guid.NewGuid().ToString("N")[..10];
        var id = await NewHouse(token, $"Lotus {marker}");

        var bySearch = (await Body(await _client.Get($"/api/v1/minihouses?search={marker}", token))).GetProperty("data");
        Assert.Equal(id, Assert.Single(bySearch.EnumerateArray()).GetProperty("id").GetGuid());

        var otherCity = (await Body(await _client.Get($"/api/v1/minihouses?search={marker}&city=Ha%20Noi", token))).GetProperty("data");
        Assert.Empty(otherCity.EnumerateArray());
    }

    [Theory]
    [InlineData("", 10.0, "name")]
    [InlineData("Valid name", 95.0, "latitude")]
    public async Task InvalidInputIsRejectedWithTheFieldName(string name, double latitude, string field)
    {
        var token = await Login();
        using var response = await Create(token, name, (decimal)latitude);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await Body(response);
        Assert.Equal("MINIHOUSE_VALIDATION", body.GetProperty("code").GetString());
        Assert.Equal(field, body.GetProperty("field").GetString());
    }

    [Fact]
    public async Task NameIsUniquePerOwnerButNotAcrossOwners()
    {
        var token = await Login();
        var name = UniqueName();
        await NewHouse(token, name);

        using var duplicate = await Create(token, name);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("MINIHOUSE_NAME_EXISTS", await Code(duplicate));

        Assert.Equal(HttpStatusCode.Created, (await Create(await OtherOwnerToken(), name)).StatusCode);
    }

    [Fact]
    public async Task OwnerCannotManageAnotherOwnersHouseAndAdminOnlyViewsIt()
    {
        var owner = await Login();
        var id = await NewHouse(await OtherOwnerToken());

        Assert.Equal(HttpStatusCode.Forbidden, (await Update(id, owner, UniqueName())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete($"/api/v1/minihouses/{id}", owner)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/minihouses/{id}/documents", owner)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddDocument(id, owner)).StatusCode);

        var mine = (await Body(await _client.Get("/api/v1/minihouses?myHouses=true", owner))).GetProperty("data");
        Assert.DoesNotContain(mine.EnumerateArray(), h => h.GetProperty("id").GetGuid() == id);

        // Permission Matrix: administrators view houses and their documents (UC-12, UC-15) but never create,
        // edit or deactivate them (UC-11, UC-13, UC-14 are owner-only).
        var admin = await Login("admin@smartliving.local");
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/minihouses/{id}/documents", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Update(id, admin, UniqueName())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete($"/api/v1/minihouses/{id}", admin)).StatusCode);
    }

    [Theory]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    [InlineData("provider@smartliving.local")]
    public async Task NonManagementRolesCannotWriteMiniHouses(string email)
    {
        var token = await Login(email);
        var id = await NewHouse(await Login());
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Update(id, token, UniqueName())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete($"/api/v1/minihouses/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddDocument(id, token)).StatusCode);
    }

    [Fact]
    public async Task MiniHousesArePrivateToTheirOwnerAndAdministrators()
    {
        var id = await NewHouse(await OtherOwnerToken());
        var owner = await Login();
        var resident = await Login("resident@smartliving.local");

        // BR-04 / BR-05: no anonymous or resident access, and another owner's house stays hidden.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/minihouses")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get($"/api/v1/minihouses/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/minihouses", resident)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/minihouses/{id}", owner)).StatusCode);
        var listed = (await Body(await _client.Get("/api/v1/minihouses", owner))).GetProperty("data");
        Assert.DoesNotContain(listed.EnumerateArray(), h => h.GetProperty("id").GetGuid() == id);
        var admin = await Login("admin@smartliving.local");
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/minihouses/{id}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/minihouses/{Guid.NewGuid()}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/minihouses", new { name = "x", address = "y" })).StatusCode);
    }

    [Fact]
    public async Task VerificationNeedsADocumentAndCanBeSubmittedOnlyOnce()
    {
        var token = await Login();
        var id = await NewHouse(token);
        var submitPath = $"/api/v1/minihouses/{id}/submit-verification";

        using var withoutDocs = await _client.Post(submitPath, new { }, token);
        Assert.Equal(HttpStatusCode.BadRequest, withoutDocs.StatusCode);
        Assert.Equal("DOCUMENTS_REQUIRED", await Code(withoutDocs));

        using var badKind = await AddDocument(id, token, "Passport");
        Assert.Equal(HttpStatusCode.BadRequest, badKind.StatusCode);
        Assert.Equal("INVALID_DOCUMENT_KIND", await Code(badKind));

        using var added = await AddDocument(id, token, "firesafety");
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        Assert.Equal("FireSafety", (await Body(added)).GetProperty("data").GetProperty("kind").GetString());

        var docs = (await Body(await _client.Get($"/api/v1/minihouses/{id}/documents", token))).GetProperty("data");
        Assert.Single(docs.EnumerateArray());

        using var submitted = await _client.Post(submitPath, new { }, token);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        Assert.Equal("Pending", (await Body(submitted)).GetProperty("data").GetProperty("verificationStatus").GetString());

        using var again = await _client.Post(submitPath, new { }, token);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("MINIHOUSE_ALREADY_PENDING", await Code(again));
    }

    [Fact]
    public async Task DocumentCanBeDeletedOnlyThroughItsOwnHouse()
    {
        var token = await Login();
        var houseA = await NewHouse(token);
        var houseB = await NewHouse(token);
        var docId = (await Body(await AddDocument(houseA, token))).GetProperty("data").GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await Delete($"/api/v1/minihouses/{houseB}/documents/{docId}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/minihouses/{houseA}/documents/{docId}", token)).StatusCode);
        var docs = (await Body(await _client.Get($"/api/v1/minihouses/{houseA}/documents", token))).GetProperty("data");
        Assert.Empty(docs.EnumerateArray());
    }

    [Fact]
    public async Task HouseWithOccupiedRoomCannotBeDeactivated()
    {
        var token = await Login();
        var id = await NewHouse(token);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var room = new Room(Guid.NewGuid(), id, "A101", 1, 20m, 3_000_000m, 2, DateTime.UtcNow);
            room.UpdateDetails("A101", 1, 20m, 3_000_000m, 2, null, null, null, RoomStatus.Occupied, DateTime.UtcNow);
            db.Rooms.Add(room);
            await db.SaveChangesAsync();
        }

        var detail = (await Body(await _client.Get($"/api/v1/minihouses/{id}", token))).GetProperty("data");
        Assert.Equal(1, detail.GetProperty("roomCount").GetInt32());
        Assert.Equal(1, detail.GetProperty("occupiedRooms").GetInt32());

        using var response = await Delete($"/api/v1/minihouses/{id}", token);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("MINIHOUSE_HAS_OCCUPIED_ROOMS", await Code(response));
    }

    private async Task<HashSet<Guid>> ListedIds(string token, string query = "")
    {
        using var response = await _client.Get($"/api/v1/minihouses{query}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Body(response)).GetProperty("data").EnumerateArray().Select(h => h.GetProperty("id").GetGuid()).ToHashSet();
    }

    [Fact]
    public async Task OwnerListsOnlyOwnHousesWhileAdminSeesAll()
    {
        var mine = await NewHouse(await Login());
        var others = await NewHouse(await OtherOwnerToken());

        var ownerView = await ListedIds(await Login());
        Assert.Contains(mine, ownerView);
        Assert.DoesNotContain(others, ownerView);

        var adminView = await ListedIds(await Login("admin@smartliving.local"));
        Assert.Contains(mine, adminView);
        Assert.Contains(others, adminView);
    }

    [Fact]
    public async Task AdminRejectsThenApprovesASubmittedHouse()
    {
        var owner = await Login();
        var admin = await Login("admin@smartliving.local");
        var id = await NewHouse(owner);
        var reviewPath = $"/api/v1/minihouses/{id}/review";

        using var notPending = await _client.Post(reviewPath, new { approved = true }, admin);
        Assert.Equal(HttpStatusCode.Conflict, notPending.StatusCode);
        Assert.Equal("MINIHOUSE_NOT_PENDING", await Code(notPending));

        Assert.Equal(HttpStatusCode.Created, (await AddDocument(id, owner)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/minihouses/{id}/submit-verification", new { }, owner)).StatusCode);

        // Documents are frozen while the administrator reviews them; only the administrator decides.
        using var locked = await AddDocument(id, owner, "FireSafety");
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("MINIHOUSE_UNDER_REVIEW", await Code(locked));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Post(reviewPath, new { approved = true }, owner)).StatusCode);

        using var noReason = await _client.Post(reviewPath, new { approved = false, reason = "  " }, admin);
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        using var rejected = await _client.Post(reviewPath, new { approved = false, reason = "Thiếu giấy phép PCCC" }, admin);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var rejectedHouse = (await Body(rejected)).GetProperty("data");
        Assert.Equal("Rejected", rejectedHouse.GetProperty("verificationStatus").GetString());
        Assert.Equal("Thiếu giấy phép PCCC", rejectedHouse.GetProperty("rejectReason").GetString());

        // After a rejection the owner may complete the file and submit again.
        Assert.Equal(HttpStatusCode.Created, (await AddDocument(id, owner, "FireSafety")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/minihouses/{id}/submit-verification", new { }, owner)).StatusCode);

        using var approved = await _client.Post(reviewPath, new { approved = true }, admin);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal("Verified", (await Body(approved)).GetProperty("data").GetProperty("verificationStatus").GetString());
    }

    [Fact]
    public async Task DeactivatedHouseCanBeReactivatedByItsOwner()
    {
        var token = await Login();
        var id = await NewHouse(token);
        var activatePath = $"/api/v1/minihouses/{id}/activate";

        using var alreadyActive = await _client.Post(activatePath, new { }, token);
        Assert.Equal(HttpStatusCode.Conflict, alreadyActive.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/minihouses/{id}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Post(activatePath, new { }, await OtherOwnerToken())).StatusCode);

        using var activated = await _client.Post(activatePath, new { }, token);
        Assert.Equal(HttpStatusCode.OK, activated.StatusCode);
        Assert.Equal("Active", (await Body(activated)).GetProperty("data").GetProperty("status").GetString());
    }
}
