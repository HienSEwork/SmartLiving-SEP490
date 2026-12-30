using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Administration;

/// <summary>FE-20 UC-95 review queue and decisions, UC-96 audit log detail and filters (owner: PhucNV).</summary>
public sealed class VerificationReviewTests : IClassFixture<AuthApiFactory>, IDisposable
{
    private static readonly byte[] PdfBytes = SampleFiles.Document("ownership certificate");

    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), $"smartliving-tests-{Guid.NewGuid():N}");
    private readonly AuthApiFactory _base;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public VerificationReviewTests(AuthApiFactory factory)
    {
        _base = factory;
        // Uploaded files go to a temporary folder instead of the working directory.
        _factory = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(new LocalFileStorage(_storageRoot));
        }));
        _client = _factory.CreateClient();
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

    private Task<string> Token(string email) => AdminTestHelpers.Login(_client, email).ContinueWith(t => t.Result.Access);

    private DateTime Now => _base.Clock.GetUtcNow().UtcDateTime;

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> work)
    {
        using var scope = _factory.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    /// <summary>A Mini-House of the demo owner; Pending (submitted <paramref name="daysAgo"/> days ago) or Draft.</summary>
    private Task<Guid> House(bool pending, int daysAgo = 0) => Db(async db =>
    {
        var id = Guid.NewGuid();
        var at = Now.AddDays(-daysAgo);
        var house = new MiniHouse(id, DatabaseInitializer.DemoIds.Owner, $"Nhà {id:N}"[..14], "12 Nguyen Trai", "An Hoa", "Ninh Kieu", "Can Tho",
            10.03m, 105.78m, at);
        if (pending)
        {
            house.SubmitForVerification(at);
            db.Add(new MiniHouseDocument(Guid.NewGuid(), id, MiniHouseDocumentKind.Ownership, "https://files.example.com/so-do.pdf",
                DatabaseInitializer.DemoIds.Owner, at));
        }
        db.Add(house);
        await db.SaveChangesAsync();
        return id;
    });

    /// <summary>A service provider profile waiting for review (submitted <paramref name="daysAgo"/> days ago).</summary>
    private Task<Guid> PendingProvider(int daysAgo = 0) => Db(async db =>
    {
        var (userId, _) = await AdminTestHelpers.NewUser(_factory.Services, UserRoles.Provider, "Chủ tiệm giặt");
        var at = Now.AddDays(-daysAgo);
        var provider = new SmartLiving.Domain.Entities.ServiceProvider(Guid.NewGuid(), userId, $"Giặt sấy {Guid.NewGuid():N}"[..20], "0901234567", "48 Tran Hung Dao", 10.03m, 105.78m, at);
        provider.SubmitForReview(at);
        db.Add(provider);
        await db.SaveChangesAsync();
        return provider.Id;
    });

    private async Task<JsonElement[]> Queue(string token, string query = "pageSize=100")
    {
        using var response = await _client.Get($"/api/v1/admin/verifications?{query}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await AdminTestHelpers.Data(response)).GetProperty("items").EnumerateArray().ToArray();
    }

    private async Task<JsonElement[]> Logs(string token, string query)
    {
        using var response = await _client.Get($"/api/v1/admin/audit-logs?{query}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await AdminTestHelpers.Data(response)).GetProperty("items").EnumerateArray().ToArray();
    }

    private async Task<HttpResponseMessage> Upload(Guid houseId, string token)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Ownership"), "kind");
        var file = new ByteArrayContent(PdfBytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "so-do.pdf");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/minihouses/{houseId}/documents") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    // ------------------------------------------------------------------ UC-95 review queue

    [Fact]
    public async Task QueueShowsPendingHousesAndProvidersOldestFirst()
    {
        var admin = await Token("admin@smartliving.local");
        var oldHouse = await House(pending: true, daysAgo: 3);
        var newProvider = await PendingProvider(daysAgo: 1);
        var draft = await House(pending: false);

        var items = await Queue(admin);
        var ids = items.Select(i => i.GetProperty("id").GetGuid()).ToList();
        Assert.True(ids.IndexOf(oldHouse) >= 0 && ids.IndexOf(oldHouse) < ids.IndexOf(newProvider));
        Assert.DoesNotContain(draft, ids);
        var house = items.Single(i => i.GetProperty("id").GetGuid() == oldHouse);
        Assert.Equal("MiniHouse", house.GetProperty("type").GetString());
        Assert.Equal("demo@smartliving.local", house.GetProperty("ownerEmail").GetString());
        Assert.Equal(1, house.GetProperty("documentCount").GetInt32());
        Assert.Equal(3, house.GetProperty("waitingDays").GetInt32());
        Assert.Contains("Ninh Kieu", house.GetProperty("address").GetString(), StringComparison.Ordinal);

        var providersOnly = await Queue(admin, "type=ServiceProvider&pageSize=100");
        Assert.All(providersOnly, i => Assert.Equal("ServiceProvider", i.GetProperty("type").GetString()));
        Assert.Contains(providersOnly, i => i.GetProperty("id").GetGuid() == newProvider);
    }

    [Theory]
    [InlineData("type=Gas", "type")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("page=0", "page")]
    public async Task InvalidQueueFiltersAreRejected(string query, string field)
    {
        using var response = await _client.Get($"/api/v1/admin/verifications?{query}", await Token("admin@smartliving.local"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(field, (await AdminTestHelpers.Body(response)).GetProperty("field").GetString());
    }

    [Theory]
    [InlineData("demo@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    public async Task OnlyAdministratorsSeeTheQueueAndTheLog(string email)
    {
        var token = await Token(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/admin/verifications", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/admin/audit-logs/actions", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/admin/audit-logs/{Guid.NewGuid()}", token)).StatusCode);
    }

    // ------------------------------------------------------------------ UC-95 decisions are audited (BR-44)

    [Fact]
    public async Task DecisionsLeaveTheQueueAndAreWrittenToTheAuditLog()
    {
        var admin = await Token("admin@smartliving.local");
        var house = await House(pending: true);
        var provider = await PendingProvider();

        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/minihouses/{house}/review", new { approved = true }, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await _client.Post($"/api/v1/providers/{provider}/review", new { approved = false, reason = "Thiếu giấy phép kinh doanh" }, admin)).StatusCode);

        var ids = (await Queue(admin)).Select(i => i.GetProperty("id").GetGuid()).ToList();
        Assert.DoesNotContain(house, ids);
        Assert.DoesNotContain(provider, ids);

        var approved = Assert.Single(await Logs(admin, $"entityName=MiniHouse&search={house}"));
        Assert.Equal("MINIHOUSE_VERIFICATION_APPROVED", approved.GetProperty("action").GetString());
        Assert.Equal("admin@smartliving.local", approved.GetProperty("actorEmail").GetString());

        // the filter matches the exact code in any case
        var rejected = Assert.Single(await Logs(admin, $"action=provider_rejected&search={provider}"));
        Assert.Equal("Thiếu giấy phép kinh doanh", rejected.GetProperty("detail").GetString());
        Assert.Equal("ServiceProvider", rejected.GetProperty("entityName").GetString());

        // UC-96 detail of one entry
        using var detail = await _client.Get($"/api/v1/admin/audit-logs/{rejected.GetProperty("id").GetGuid()}", admin);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var entry = await AdminTestHelpers.Data(detail);
        Assert.Equal(provider.ToString(), entry.GetProperty("entityId").GetString());
        Assert.Equal("ADMIN", entry.GetProperty("actorRole").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/admin/audit-logs/{Guid.NewGuid()}", admin)).StatusCode);

        // the action list offers the new codes as filters
        var actions = (await AdminTestHelpers.Data(await _client.Get("/api/v1/admin/audit-logs/actions", admin))).EnumerateArray()
            .Select(a => a.GetProperty("action").GetString()).ToList();
        Assert.Contains("MINIHOUSE_VERIFICATION_APPROVED", actions);
        Assert.Contains("PROVIDER_REJECTED", actions);
    }

    [Fact]
    public async Task CodesOfEveryFeatureCanBeFilteredWhateverTheirSpelling()
    {
        var admin = await Token("admin@smartliving.local");
        var marker = Guid.NewGuid().ToString();
        await Db(async db =>
        {
            db.AuditLogs.Add(new AuditLog(Guid.NewGuid(), DatabaseInitializer.DemoIds.Owner, "ConfirmPayment", "Payment", marker, "1.500.000", null, null, Now));
            return await db.SaveChangesAsync();
        });

        Assert.Single(await Logs(admin, $"action=ConfirmPayment&search={marker}"));
        Assert.Single(await Logs(admin, $"action=CONFIRMPAYMENT&search={marker}"));
        Assert.Empty(await Logs(admin, $"action=Confirm_Payment&search={marker}"));    // '_' is not a wildcard
        Assert.Empty(await Logs(admin, $"action=Confirm%25&search={marker}"));         // '%' is not a wildcard
    }

    [Fact]
    public async Task DateFilterUsesTheVietnamDay()
    {
        var admin = await Token("admin@smartliving.local");
        var marker = Guid.NewGuid().ToString();
        await Db(async db =>
        {
            // 23:59 on 11/12, 00:00 and 23:59 on 12/12, 00:00 on 13/12 in Vietnam (UTC+7).
            foreach (var (detail, at) in new[]
            {
                ("before", new DateTime(2026, 12, 11, 16, 59, 0, DateTimeKind.Utc)),
                ("first", new DateTime(2026, 12, 11, 17, 0, 0, DateTimeKind.Utc)),
                ("last", new DateTime(2026, 12, 12, 16, 59, 0, DateTimeKind.Utc)),
                ("after", new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc)),
            })
            {
                db.AuditLogs.Add(new AuditLog(Guid.NewGuid(), null, "ConfirmPayment", "Payment", marker, detail, null, null, at));
            }
            return await db.SaveChangesAsync();
        });

        var day = await Logs(admin, $"search={marker}&from=2026-12-12&to=2026-12-12");
        Assert.Equal(["last", "first"], day.Select(l => l.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task AHouseWaitingForReviewCannotBeEditedUntilItIsDecided()
    {
        var owner = await Token("demo@smartliving.local");
        var admin = await Token("admin@smartliving.local");
        var house = await House(pending: true, daysAgo: 5);
        var change = new { name = $"Nhà {Guid.NewGuid():N}"[..14], address = "99 Le Loi", city = "Can Tho" };

        using var locked = await _client.Put($"/api/v1/minihouses/{house}", change, owner);
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("MINIHOUSE_UNDER_REVIEW", (await AdminTestHelpers.Body(locked)).GetProperty("code").GetString());
        var queued = (await Queue(admin)).Single(i => i.GetProperty("id").GetGuid() == house);
        Assert.Equal(5, queued.GetProperty("waitingDays").GetInt32());     // it keeps its place in the queue
        Assert.StartsWith("12 Nguyen Trai", queued.GetProperty("address").GetString(), StringComparison.Ordinal);

        await _client.Post($"/api/v1/minihouses/{house}/review", new { approved = false, reason = "Sai địa chỉ" }, admin);
        Assert.Equal(HttpStatusCode.OK, (await _client.Put($"/api/v1/minihouses/{house}", change, owner)).StatusCode);
    }

    [Fact]
    public async Task ChangingTheAddressOfAVerifiedHouseNeedsANewReview()
    {
        var owner = await Token("demo@smartliving.local");
        var admin = await Token("admin@smartliving.local");
        var house = await House(pending: true);
        await _client.Post($"/api/v1/minihouses/{house}/review", new { approved = true }, admin);
        var name = $"Nhà {Guid.NewGuid():N}"[..14];

        async Task<string?> Save(string address, string? ward)
        {
            using var saved = await _client.Put($"/api/v1/minihouses/{house}",
                new { name, address, ward, city = "Can Tho", description = "Mới sơn lại" }, owner);
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            return (await AdminTestHelpers.Data(saved)).GetProperty("verificationStatus").GetString();
        }

        // Name, description, letter case and the old district do not touch the approval.
        Assert.Equal(VerificationStatus.Verified, await Save("12 nguyen trai", "An Hoa"));
        Assert.Equal(VerificationStatus.Draft, await Save("99 Le Loi", "An Hoa"));
        var log = Assert.Single(await Logs(admin, $"action=MINIHOUSE_VERIFICATION_RESET&search={house}"));
        Assert.Contains("99 Le Loi", log.GetProperty("detail").GetString(), StringComparison.Ordinal);

        // Draft: the owner can add documents for the new address and submit again.
        Assert.Equal(HttpStatusCode.Created, (await Upload(house, owner)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/minihouses/{house}/submit-verification", new { }, owner)).StatusCode);
        Assert.Contains(await Queue(admin), i => i.GetProperty("id").GetGuid() == house);
    }

    [Fact]
    public async Task SuspendingAndReinstatingAProviderIsWrittenToTheAuditLog()
    {
        var admin = await Token("admin@smartliving.local");
        var provider = await PendingProvider();
        var suspend = new { reason = "Địa chỉ không có thật" };
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/providers/{provider}/deactivate", suspend, admin)).StatusCode);
        // Suspending again changes nothing, so it is not logged twice.
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/providers/{provider}/deactivate", suspend, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/providers/{provider}/reinstate", new { }, admin)).StatusCode);

        var suspended = Assert.Single(await Logs(admin, $"action=PROVIDER_SUSPENDED&search={provider}"));
        Assert.Equal("Địa chỉ không có thật", suspended.GetProperty("detail").GetString());
        Assert.Equal("admin@smartliving.local", suspended.GetProperty("actorEmail").GetString());
        var reinstated = Assert.Single(await Logs(admin, $"action=PROVIDER_REINSTATED&search={provider}"));
        Assert.Equal("admin@smartliving.local", reinstated.GetProperty("actorEmail").GetString());
    }

    // ------------------------------------------------------------------ UC-95 two administrators at once

    [Fact]
    public async Task ASecondDecisionOnTheSameFileCannotOverwriteTheFirst()
    {
        var house = await House(pending: true);
        using var first = _factory.Services.CreateScope();
        using var second = _factory.Services.CreateScope();
        var db1 = first.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var db2 = second.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var seenByFirst = await db1.MiniHouses.SingleAsync(h => h.Id == house);
        var seenBySecond = await db2.MiniHouses.SingleAsync(h => h.Id == house);   // both still see Pending

        seenByFirst.ApproveVerification(DatabaseInitializer.DemoIds.Admin, Now);
        await db1.SaveChangesAsync();
        seenBySecond.RejectVerification(DatabaseInitializer.DemoIds.Admin, "Giấy tờ mờ", Now);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());

        var stored = await Db(db => db.MiniHouses.AsNoTracking().SingleAsync(h => h.Id == house));
        Assert.Equal(VerificationStatus.Verified, stored.VerificationStatus);

        var provider = await PendingProvider();
        using var third = _factory.Services.CreateScope();
        using var fourth = _factory.Services.CreateScope();
        var db3 = third.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var db4 = fourth.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var p3 = await db3.ServiceProviders.SingleAsync(p => p.Id == provider);
        var p4 = await db4.ServiceProviders.SingleAsync(p => p.Id == provider);
        p3.Review(true, null, DatabaseInitializer.DemoIds.Admin, Now);
        await db3.SaveChangesAsync();
        p4.Review(false, "Sai địa chỉ", DatabaseInitializer.DemoIds.Admin, Now);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db4.SaveChangesAsync());
    }

    // ------------------------------------------------------------------ UC-95 private document files

    [Fact]
    public async Task UploadedDocumentIsStreamedOnlyToItsOwnerAndAdministrators()
    {
        var owner = await Token("demo@smartliving.local");
        var admin = await Token("admin@smartliving.local");
        var (_, otherEmail) = await AdminTestHelpers.NewUser(_factory.Services, UserRoles.Owner, "Chủ nhà khác");
        var other = await Token(otherEmail);
        var house = await House(pending: false);

        using var uploaded = await Upload(house, owner);
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var documentId = (await AdminTestHelpers.Data(uploaded)).GetProperty("id").GetGuid();
        var path = $"/api/v1/minihouses/{house}/documents/{documentId}/file";

        foreach (var token in new[] { owner, admin })
        {
            using var file = await _client.Get(path, token);
            Assert.Equal(HttpStatusCode.OK, file.StatusCode);
            Assert.Equal("application/pdf", file.Content.Headers.ContentType?.MediaType);
            Assert.Equal(PdfBytes, await file.Content.ReadAsByteArrayAsync());
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get(path, other)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/minihouses/{house}/documents/{Guid.NewGuid()}/file", admin)).StatusCode);

        // a document given as an external link has no stored file: the client opens the link itself
        using var link = await _client.Post($"/api/v1/minihouses/{house}/documents/json",
            new { kind = "Other", fileUrl = "https://files.example.com/pccc.pdf" }, owner);
        var linkId = (await AdminTestHelpers.Data(link)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/minihouses/{house}/documents/{linkId}/file", admin)).StatusCode);
    }
}
