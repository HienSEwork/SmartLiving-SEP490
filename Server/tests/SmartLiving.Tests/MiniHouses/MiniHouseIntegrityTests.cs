using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.MiniHouses;

/// <summary>
/// FE-03 rules that keep the verification (BR-11) and the deactivation (BR-12) trustworthy: what was verified cannot be
/// swapped afterwards, only the owner files documents, a link never reaches a stored file, and an inactive Mini-House
/// takes no contract or resident.
/// </summary>
public sealed class MiniHouseIntegrityTests : IClassFixture<OccupancyApiFactory>, IDisposable
{
    private const string Owner = "demo@smartliving.local";
    private const string Admin = "admin@smartliving.local";

    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), $"smartliving-tests-{Guid.NewGuid():N}");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public MiniHouseIntegrityTests(OccupancyApiFactory factory)
    {
        _factory = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(new LocalFileStorage(_storageRoot));
        }));
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Remove("X-Gateway-Secret");
        _client.DefaultRequestHeaders.Add("X-Gateway-Secret", OccupancyApiFactory.GatewaySecret);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        if (Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }
    }

    // ------------------------------------------------------------------ helpers

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");

    private static async Task Refused(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"expected {(int)status} {code}, got {(int)response.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }

    private async Task<string> Login(string email)
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> work)
    {
        using var scope = _factory.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private async Task<string> OtherOwner()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        await Db(async db =>
        {
            db.Users.Add(new User(Guid.NewGuid(), email, "Other owner", null, UserRoles.Owner,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });
        return await Login(email);
    }

    private static object Details(string name, string address = "56 Nguyen Van Cu", string ward = "An Binh", string city = "Can Tho",
        decimal? latitude = 10.03m, decimal? longitude = 105.77m, string? description = null) =>
        new { name, address, ward, city, latitude, longitude, description };

    private async Task<(Guid Id, string Name)> NewHouse(string token)
    {
        var name = $"House {Guid.NewGuid():N}";
        using var response = await _client.Post("/api/v1/minihouses", Details(name), token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await Data(response)).GetProperty("id").GetGuid(), name);
    }

    private Task<HttpResponseMessage> AddLink(Guid house, string token, string url = "https://files.example.com/so-do.pdf", string kind = "Ownership") =>
        _client.Post($"/api/v1/minihouses/{house}/documents/json", new { kind, fileUrl = url }, token);

    private Task<HttpResponseMessage> Submit(Guid house, string token) =>
        _client.Post($"/api/v1/minihouses/{house}/submit-verification", new { }, token);

    private async Task<HttpResponseMessage> Delete(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private async Task<JsonElement> House(Guid id, string token) => await Data(await _client.Get($"/api/v1/minihouses/{id}", token));

    private async Task<(Guid Id, string Name, Guid Document)> PendingHouse(string owner)
    {
        var (id, name) = await NewHouse(owner);
        var document = (await Data(await AddLink(id, owner))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Submit(id, owner)).StatusCode);
        return (id, name, document);
    }

    private async Task<(Guid Id, string Name, Guid Document)> VerifiedHouse(string owner)
    {
        var house = await PendingHouse(owner);
        using var approved = await _client.Post($"/api/v1/minihouses/{house.Id}/review", new { approved = true }, await Login(Admin));
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        return house;
    }

    /// <summary>A room of the house and an active resident of the demo owner.</summary>
    private Task<(Guid Room, Guid Resident)> RoomAndResident(Guid house) => Db(async db =>
    {
        var room = new Room(Guid.NewGuid(), house, "A101", 1, 20m, 3_000_000m, 2, DateTime.UtcNow);
        var id = Guid.NewGuid();
        db.Rooms.Add(room);
        db.Residents.Add(new Resident(id, DatabaseInitializer.DemoIds.Owner, null, $"Resident {id:N}", id.ToString("N")[..12],
            "0901234567", null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (room.Id, id);
    });

    private Task<int> Audits(Guid house, string action) =>
        Db(db => Task.FromResult(db.AuditLogs.Count(a => a.EntityId == house.ToString() && a.Action == action)));

    // ------------------------------------------------------------------ BR-11: what was verified stays what was verified

    [Fact]
    public async Task MovingAVerifiedHouseToAnotherAddressNeedsANewReview()
    {
        var owner = await Login(Owner);
        var (id, name, _) = await VerifiedHouse(owner);

        // Name, description and map position do not change what the administrator checked.
        using var renamed = await _client.Put($"/api/v1/minihouses/{id}", Details($"{name} B", description: "New paint", latitude: 10.04m), owner);
        Assert.Equal("Verified", (await Data(renamed)).GetProperty("verificationStatus").GetString());

        using var moved = await _client.Put($"/api/v1/minihouses/{id}", Details(name, address: "999 Le Loi", ward: "Ben Nghe", city: "Ho Chi Minh"), owner);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal("Draft", (await Data(moved)).GetProperty("verificationStatus").GetString());
        Assert.Equal(1, await Audits(id, "MINIHOUSE_VERIFICATION_RESET"));

        // The owner files the house again and gets it verified at the new address.
        Assert.Equal(HttpStatusCode.OK, (await Submit(id, owner)).StatusCode);
    }

    [Fact]
    public async Task AHouseUnderReviewCannotBeEdited()
    {
        var owner = await Login(Owner);
        var (id, name, _) = await PendingHouse(owner);
        await Refused(await _client.Put($"/api/v1/minihouses/{id}", Details(name, address: "999 Le Loi"), owner),
            HttpStatusCode.Conflict, "MINIHOUSE_UNDER_REVIEW");
        Assert.Equal("56 Nguyen Van Cu", (await House(id, owner)).GetProperty("address").GetString());
    }

    [Fact]
    public async Task DocumentsOfAVerifiedHouseAreKeptAsEvidence()
    {
        var owner = await Login(Owner);
        var (id, _, document) = await VerifiedHouse(owner);
        await Refused(await Delete($"/api/v1/minihouses/{id}/documents/{document}", owner), HttpStatusCode.Conflict, "MINIHOUSE_ALREADY_VERIFIED");
        await Refused(await AddLink(id, owner), HttpStatusCode.Conflict, "MINIHOUSE_ALREADY_VERIFIED");
    }

    [Fact]
    public async Task OnlyOtherDocumentsAreNotEnoughToSubmit()
    {
        var owner = await Login(Owner);
        var (id, _) = await NewHouse(owner);
        Assert.Equal(HttpStatusCode.Created, (await AddLink(id, owner, kind: "Other")).StatusCode);
        await Refused(await Submit(id, owner), HttpStatusCode.BadRequest, "DOCUMENTS_REQUIRED");
    }

    [Fact]
    public async Task AdministratorsReviewButNeverFileDocumentsForTheOwner()
    {
        var owner = await Login(Owner);
        var admin = await Login(Admin);
        var (id, _) = await NewHouse(owner);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddLink(id, admin)).StatusCode);

        var document = (await Data(await AddLink(id, owner))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await Submit(id, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete($"/api/v1/minihouses/{id}/documents/{document}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/minihouses/{id}/documents", admin)).StatusCode);
    }

    // ------------------------------------------------------------------ BR-05 / BR-08: private files stay private

    [Fact]
    public async Task ADocumentLinkCannotReachAnotherOwnersPrivateFile()
    {
        var victim = await OtherOwner();
        var (victimHouse, _) = await NewHouse(victim);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Ownership"), "kind");
        form.Add(new ByteArrayContent(SampleFiles.Png), "file", "so-do.png");
        using var upload = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/minihouses/{victimHouse}/documents") { Content = form };
        upload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", victim);
        using var uploaded = await _client.SendAsync(upload);
        var storageKey = (await Data(uploaded)).GetProperty("fileUrl").GetString()!;

        var owner = await Login(Owner);
        var (id, _) = await NewHouse(owner);
        using var linked = await AddLink(id, owner, storageKey);
        if (linked.IsSuccessStatusCode)
        {
            var document = (await Data(linked)).GetProperty("id").GetGuid();
            using var stolen = await _client.Get($"/api/v1/minihouses/{id}/documents/{document}/file", owner);
            Assert.Fail($"The other owner's private file was served: {(int)stolen.StatusCode}, {(await stolen.Content.ReadAsByteArrayAsync()).Length} bytes.");
        }
        await Refused(linked, HttpStatusCode.BadRequest, "INVALID_DOCUMENT_LINK");
    }

    [Theory]
    [InlineData("so-do.pdf")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///c:/windows/win.ini")]
    [InlineData("https://")]
    public async Task ADocumentLinkMustBeAWebAddress(string url)
    {
        var owner = await Login(Owner);
        var (id, _) = await NewHouse(owner);
        await Refused(await AddLink(id, owner, url), HttpStatusCode.BadRequest, "INVALID_DOCUMENT_LINK");
        await Refused(await AddLink(id, owner, "https://files.example.com/" + new string('a', 500)), HttpStatusCode.BadRequest, "INVALID_DOCUMENT_LINK");
    }

    // ------------------------------------------------------------------ BR-12: deactivation

    [Fact]
    public async Task AResidentWaitingToMoveInBlocksDeactivation()
    {
        var owner = await Login(Owner);
        var (id, _) = await NewHouse(owner);
        var (room, resident) = await RoomAndResident(id);
        using var assigned = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = room, residentId = resident, checkInDate = VietnamTime.DateOf(DateTime.UtcNow), isRepresentative = true }, owner);
        Assert.True(assigned.IsSuccessStatusCode, await assigned.Content.ReadAsStringAsync());

        await Refused(await Delete($"/api/v1/minihouses/{id}", owner), HttpStatusCode.Conflict, "MINIHOUSE_HAS_OCCUPIED_ROOMS");
    }

    [Fact]
    public async Task DeactivatingTwiceIsRefusedAndAuditedOnce()
    {
        var owner = await Login(Owner);
        var (id, _) = await NewHouse(owner);
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/minihouses/{id}", owner)).StatusCode);
        await Refused(await Delete($"/api/v1/minihouses/{id}", owner), HttpStatusCode.Conflict, "MINIHOUSE_ALREADY_INACTIVE");
        Assert.Equal(1, await Audits(id, "MINIHOUSE_DEACTIVATED"));
    }

    [Fact]
    public async Task DeactivationWithdrawsThePendingReview()
    {
        var owner = await Login(Owner);
        var (id, _, _) = await PendingHouse(owner);
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/minihouses/{id}", owner)).StatusCode);

        Assert.Equal("Draft", (await House(id, owner)).GetProperty("verificationStatus").GetString());
        await Refused(await Submit(id, owner), HttpStatusCode.Conflict, "MINIHOUSE_INACTIVE");
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/minihouses/{id}/activate", new { }, owner)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Submit(id, owner)).StatusCode);
    }

    [Fact]
    public async Task AnInactiveHouseTakesNoContractAndNoResident()
    {
        var owner = await Login(Owner);
        var (id, _) = await NewHouse(owner);
        var (room, resident) = await RoomAndResident(id);
        var today = VietnamTime.DateOf(DateTime.UtcNow);
        var terms = new { roomId = room, residentId = resident, startDate = today, endDate = today.AddMonths(6), monthlyRent = 3_000_000m, depositAmount = 0m, paymentDueDay = 5 };
        using var draft = await _client.Post("/api/v1/contracts", terms, owner);
        Assert.True(draft.IsSuccessStatusCode, await draft.Content.ReadAsStringAsync());
        var contract = (await Data(draft)).GetProperty("id").GetGuid();

        // A draft does not block deactivation (BR-12), but it cannot start while the house is closed.
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/minihouses/{id}", owner)).StatusCode);
        var deposit = new { depositAmount = 0m, depositReceivedOn = today, paymentMethod = "Cash" };
        await Refused(await _client.Post($"/api/v1/contracts/{contract}/activate", deposit, owner), HttpStatusCode.Conflict, "MINIHOUSE_INACTIVE");
        await Refused(await _client.Post("/api/v1/contracts", terms, owner), HttpStatusCode.Conflict, "MINIHOUSE_INACTIVE");
        await Refused(await _client.Post("/api/v1/occupancies/assign",
            new { roomId = room, residentId = resident, checkInDate = today, isRepresentative = true }, owner), HttpStatusCode.Conflict, "MINIHOUSE_INACTIVE");

        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/minihouses/{id}/activate", new { }, owner)).StatusCode);
        using var started = await _client.Post($"/api/v1/contracts/{contract}/activate", deposit, owner);
        Assert.True(started.IsSuccessStatusCode, await started.Content.ReadAsStringAsync());
    }

    // ------------------------------------------------------------------ input and search

    [Fact]
    public async Task AMapPositionNeedsBothCoordinates()
    {
        var owner = await Login(Owner);
        using var response = await _client.Post("/api/v1/minihouses", Details($"House {Guid.NewGuid():N}", longitude: null), owner);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("longitude", (await Body(response)).GetProperty("field").GetString());
    }

    [Fact]
    public async Task SearchTreatsWildcardsAsPlainText()
    {
        var owner = await Login(Owner);
        await NewHouse(owner);
        var found = await Data(await _client.Get("/api/v1/minihouses?search=%25", owner));
        Assert.Empty(found.EnumerateArray());
    }
}
