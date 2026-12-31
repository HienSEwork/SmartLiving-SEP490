using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Api.Extensions;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Profile;

/// <summary>End-to-end tests of FE-02 Profile Management (UC-07 … UC-10) through the HTTP API.</summary>
public sealed class ProfileApiTests : IClassFixture<AuthApiFactory>, IDisposable
{
    private static readonly byte[] PngBytes = SampleFiles.Png;
    private static readonly byte[] PdfBytes = SampleFiles.Pdf;

    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), $"smartliving-tests-{Guid.NewGuid():N}");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProfileApiTests(AuthApiFactory factory)
    {
        // Uploaded files go to a temporary folder instead of the working directory.
        _factory = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(new LocalFileStorage(_storageRoot));
        }));
        _client = _factory.CreateClient();      // carries the gateway secret (AuthApiFactory.ConfigureClient)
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

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    /// <summary>Creates an active account directly in the database (password: the demo password) and logs in.</summary>
    private async Task<(Guid Id, string Token)> NewUser(string role)
    {
        var id = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            db.Users.Add(new User(id, $"u{id:N}@example.com", "Test User", null, role,
                DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }
        var login = await _client.Post("/api/v1/auth/login", new { email = $"u{id:N}@example.com", password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (id, (await Body(login)).GetProperty("data").GetProperty("accessToken").GetString()!);
    }

    private async Task<HttpResponseMessage> Upload(HttpMethod method, string path, string token, byte[] bytes, string fileName,
        string contentType, string? docType = null)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        if (docType is not null)
        {
            form.Add(new StringContent(docType), "docType");
        }
        using var request = new HttpRequestMessage(method, path) { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    // ------------------------------------------------------------------ UC-07 View Profile

    [Fact]
    public async Task ViewProfileReturnsTheSignedInUser()
    {
        var (id, token) = await NewUser(UserRoles.Owner);

        var response = await _client.Get("/api/v1/profile", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await Body(response)).GetProperty("data");
        Assert.Equal(id, data.GetProperty("id").GetGuid());
        Assert.Equal("Test User", data.GetProperty("displayName").GetString());
        Assert.Equal(UserRoles.Owner, data.GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("avatarUrl").ValueKind);
    }

    [Fact]
    public async Task ProfileRequiresAuthentication()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Put("/api/v1/profile", new { displayName = "X" })).StatusCode);
    }

    // ------------------------------------------------------------------ UC-08 Update Profile

    [Fact]
    public async Task UpdateProfileSavesAccountAndPersonalFields()
    {
        var (_, token) = await NewUser(UserRoles.Resident);

        var update = await _client.Put("/api/v1/profile", new
        {
            displayName = "  Nguyen Van B  ",
            phone = "+84901234567",
            dateOfBirth = "2000-01-15",
            gender = "female",
            address = "12 Nguyen Van Cu, Can Tho",
        }, token);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var profile = (await Body(await _client.Get("/api/v1/profile", token))).GetProperty("data");
        Assert.Equal("Nguyen Van B", profile.GetProperty("displayName").GetString());
        Assert.Equal("+84901234567", profile.GetProperty("phone").GetString());
        Assert.Equal("2000-01-15", profile.GetProperty("dateOfBirth").GetString());
        Assert.Equal(Gender.Female, profile.GetProperty("gender").GetString());
        Assert.Equal("12 Nguyen Van Cu, Can Tho", profile.GetProperty("address").GetString());

        // Display name and phone live on the account, so the auth "me" endpoint sees the change too.
        var me = (await Body(await _client.Get("/api/v1/auth/me", token))).GetProperty("data");
        Assert.Equal("Nguyen Van B", me.GetProperty("displayName").GetString());
    }

    [Theory]
    [InlineData("", "0901234567", null, null, null, "MSG02", "displayName")]
    [InlineData("   ", null, null, null, null, "MSG02", "displayName")]
    [InlineData("A", null, null, null, null, "MSG03", "displayName")]
    [InlineData("<script>x</script>", null, null, null, null, "MSG03", "displayName")]
    [InlineData("!!", null, null, null, null, "MSG03", "displayName")]
    [InlineData("12345", null, null, null, null, "MSG03", "displayName")]
    [InlineData("Name", "12ab", null, null, null, "MSG03", "phone")]
    [InlineData("Name", "12345678", null, null, null, "MSG03", "phone")]
    [InlineData("Name", "+849012345678", null, null, null, "MSG03", "phone")]
    [InlineData("Name", null, "2999-01-01", null, null, "MSG03", "dateOfBirth")]
    [InlineData("Name", null, "1800-01-01", null, null, "MSG03", "dateOfBirth")]
    [InlineData("Name", null, null, "Unknown", null, "MSG03", "gender")]
    [InlineData("Name", null, null, null, "ab", "MSG03", "address")]
    [InlineData("Name", null, null, null, "12 <b>Le Loi</b>", "MSG03", "address")]
    public async Task UpdateProfileRejectsInvalidInputAndKeepsData(string displayName, string? phone, string? dob, string? gender,
        string? address, string code, string field)
    {
        var (_, token) = await NewUser(UserRoles.Resident);

        var response = await _client.Put("/api/v1/profile", new { displayName, phone, dateOfBirth = dob, gender, address }, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
        var profile = (await Body(await _client.Get("/api/v1/profile", token))).GetProperty("data");
        Assert.Equal("Test User", profile.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task UpdateProfileNormalisesSpacingAndPhoneSeparators()
    {
        var (_, token) = await NewUser(UserRoles.Owner);

        var response = await _client.Put("/api/v1/profile", new
        {
            displayName = "  Nhà   trọ  Minh-Anh (Q.1)  ",
            phone = "090 123.4567",
            address = "  12   Lê Lợi,  Quận 1  ",
        }, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await Body(response)).GetProperty("data");
        Assert.Equal("Nhà trọ Minh-Anh (Q.1)", data.GetProperty("displayName").GetString());
        Assert.Equal("0901234567", data.GetProperty("phone").GetString());
        Assert.Equal("12 Lê Lợi, Quận 1", data.GetProperty("address").GetString());
    }

    [Fact]
    public async Task UserMustBeAtLeastSixteen()
    {
        var (_, token) = await NewUser(UserRoles.Resident);
        var today = VietnamTime.DateOf(DateTime.UtcNow);

        var tooYoung = await _client.Put("/api/v1/profile", new { displayName = "Name", dateOfBirth = today.AddYears(-16).AddDays(1) }, token);
        var sixteen = await _client.Put("/api/v1/profile", new { displayName = "Name", dateOfBirth = today.AddYears(-16).AddDays(-1) }, token);

        Assert.Equal(HttpStatusCode.BadRequest, tooYoung.StatusCode);
        Assert.Equal("dateOfBirth", (await Body(tooYoung)).GetProperty("field").GetString());
        Assert.Equal(HttpStatusCode.OK, sixteen.StatusCode);
    }

    // ------------------------------------------------------------------ UC-09 Update Avatar

    [Fact]
    public async Task UploadAvatarStoresTheImageAndServesItBack()
    {
        var (_, token) = await NewUser(UserRoles.Technician);

        var upload = await Upload(HttpMethod.Put, "/api/v1/profile/avatar", token, PngBytes, "me.png", "image/png");

        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var avatarUrl = (await Body(upload)).GetProperty("data").GetProperty("avatarUrl").GetString();
        Assert.StartsWith("profile/avatar?v=", avatarUrl, StringComparison.Ordinal);

        var avatar = await _client.Get("/api/v1/profile/avatar", token);
        Assert.Equal(HttpStatusCode.OK, avatar.StatusCode);
        Assert.Equal("image/png", avatar.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await avatar.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task AvatarTypeIsCheckedFromContentNotFromTheFileName()
    {
        var (_, token) = await NewUser(UserRoles.Owner);

        var fake = await Upload(HttpMethod.Put, "/api/v1/profile/avatar", token, "not an image"u8.ToArray(), "photo.png", "image/png");
        var pdf = await Upload(HttpMethod.Put, "/api/v1/profile/avatar", token, PdfBytes, "photo.pdf", "application/pdf");

        Assert.Equal(HttpStatusCode.BadRequest, fake.StatusCode);
        Assert.Equal("MSG03", await Code(fake));
        Assert.Equal(HttpStatusCode.BadRequest, pdf.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get("/api/v1/profile/avatar", token)).StatusCode);
    }

    [Fact]
    public async Task IdentityDocumentsThatOnlyFakeTheFileHeaderAreRefused()
    {
        var (_, token) = await NewUser(UserRoles.Resident);
        var cut = SampleFiles.Png[..20];   // PNG signature and IHDR, but the image never ends

        var forged = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, SampleFiles.ForgedPdf, "cccd.pdf", "application/pdf", "IdCard");
        var truncated = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, cut, "cccd.png", "image/png", "IdCard");

        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, truncated.StatusCode);
        Assert.Empty((await Body(await _client.Get("/api/v1/profile/identity-documents", token))).GetProperty("data").EnumerateArray());
    }

    [Fact]
    public async Task AvatarLargerThanTwoMegabytesIsRejected()
    {
        var (_, token) = await NewUser(UserRoles.Owner);
        var big = new byte[2 * 1024 * 1024 + 1];
        PngBytes.CopyTo(big, 0);

        var response = await Upload(HttpMethod.Put, "/api/v1/profile/avatar", token, big, "big.png", "image/png");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("MSG03", await Code(response));
    }

    [Fact]
    public async Task AvatarWithoutFileIsRejected()
    {
        var (_, token) = await NewUser(UserRoles.Owner);
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/profile/avatar") { Content = new MultipartFormDataContent { { new StringContent("x"), "other" } } };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("MSG02", await Code(response));
    }

    // ------------------------------------------------------------------ UC-10 Upload Identity Documents

    [Fact]
    public async Task ResidentUploadsListsAndDownloadsAnIdentityDocument()
    {
        var (_, token) = await NewUser(UserRoles.Resident);

        var upload = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, PdfBytes, "cccd.pdf", "application/pdf", "idcard");

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var document = (await Body(upload)).GetProperty("data");
        Assert.Equal(IdentityDocumentType.IdCard, document.GetProperty("docType").GetString());
        Assert.Equal(IdentityDocumentStatus.Uploaded, document.GetProperty("status").GetString());
        Assert.False(document.TryGetProperty("fileUrl", out _));    // the private path is never exposed
        var id = document.GetProperty("id").GetGuid();

        var list = (await Body(await _client.Get("/api/v1/profile/identity-documents", token))).GetProperty("data");
        Assert.Equal(id, Assert.Single(list.EnumerateArray()).GetProperty("id").GetGuid());

        var file = await _client.Get($"/api/v1/profile/identity-documents/{id}/file", token);
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("application/pdf", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PdfBytes, await file.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task IdentityDocumentOfAnotherResidentCannotBeRead()
    {
        var (_, owner) = await NewUser(UserRoles.Resident);
        var (_, other) = await NewUser(UserRoles.Resident);
        var upload = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", owner, PngBytes, "card.png", "image/png", "StudentCard");
        var id = (await Body(upload)).GetProperty("data").GetProperty("id").GetGuid();

        var response = await _client.Get($"/api/v1/profile/identity-documents/{id}/file", other);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty((await Body(await _client.Get("/api/v1/profile/identity-documents", other))).GetProperty("data").EnumerateArray());
    }

    [Fact]
    public async Task AResidentCanKeepAtMostTenIdentityDocuments()
    {
        var (_, token) = await NewUser(UserRoles.Resident);
        for (var i = 0; i < 10; i++)
        {
            var ok = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, PdfBytes, $"doc{i}.pdf", "application/pdf", "Other");
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        }

        var eleventh = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, PdfBytes, "doc10.pdf", "application/pdf", "Other");

        Assert.Equal(HttpStatusCode.Conflict, eleventh.StatusCode);
        Assert.Equal("IDENTITY_DOCUMENT_LIMIT", await Code(eleventh));
        Assert.Equal(10, (await Body(await _client.Get("/api/v1/profile/identity-documents", token))).GetProperty("data").GetArrayLength());
    }

    [Fact]
    public async Task EmptyAvatarFileIsRejected()
    {
        var (_, token) = await NewUser(UserRoles.Owner);

        var response = await Upload(HttpMethod.Put, "/api/v1/profile/avatar", token, [], "empty.png", "image/png");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("MSG02", await Code(response));
    }

    [Fact]
    public async Task OnlyResidentsCanUploadIdentityDocuments()
    {
        var (_, token) = await NewUser(UserRoles.Owner);

        var response = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, PdfBytes, "id.pdf", "application/pdf", "IdCard");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(null, "MSG02", "docType")]
    [InlineData("DriverLicense", "MSG03", "docType")]
    public async Task IdentityDocumentTypeIsValidated(string? docType, string code, string field)
    {
        var (_, token) = await NewUser(UserRoles.Resident);

        var response = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, PdfBytes, "id.pdf", "application/pdf", docType);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
        Assert.Empty((await Body(await _client.Get("/api/v1/profile/identity-documents", token))).GetProperty("data").EnumerateArray());
    }

    // ------------------------------------------------------------------ Replacement ID cards verified by the owner

    /// <summary>Makes <paramref name="ownerId"/> the managing owner of the resident account <paramref name="residentUserId"/>.</summary>
    private async Task LinkResident(Guid ownerId, Guid residentUserId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var cccd = string.Concat(Enumerable.Range(0, 12).Select(_ => (char)('0' + Random.Shared.Next(10))));
        db.Residents.Add(new Resident(Guid.NewGuid(), ownerId, residentUserId, "Cư dân thử", cccd, "0901234567", null, null, DateTime.UtcNow));
        await db.SaveChangesAsync();
    }

    private async Task<int> NotificationCount(Guid userId, Guid documentId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        return await db.Notifications.CountAsync(n => n.UserId == userId && n.ReferenceId == documentId);
    }

    private async Task<Guid> UploadIdCard(string token)
    {
        var response = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", token, PngBytes, "cccd.png", "image/png", "IdCard");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Body(response)).GetProperty("data").GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task FirstIdCardIsAcceptedAndTheSecondWaitsForTheOwner()
    {
        var (ownerId, owner) = await NewUser(UserRoles.Owner);
        var (residentId, resident) = await NewUser(UserRoles.Resident);
        await LinkResident(ownerId, residentId);

        var first = await UploadIdCard(resident);
        var second = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", resident, PngBytes, "cccd2.png", "image/png", "IdCard");
        var secondData = (await Body(second)).GetProperty("data");
        var third = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", resident, PngBytes, "cccd3.png", "image/png", "IdCard");
        var passport = await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", resident, PdfBytes, "pp.pdf", "application/pdf", "Passport");

        Assert.False((await Body(await _client.Get("/api/v1/profile/identity-documents", resident))).GetProperty("data")
            .EnumerateArray().Single(d => d.GetProperty("id").GetGuid() == first).GetProperty("requiresReview").GetBoolean());
        Assert.True(secondData.GetProperty("requiresReview").GetBoolean());
        Assert.Equal(IdentityDocumentStatus.Uploaded, secondData.GetProperty("status").GetString());
        var secondId = secondData.GetProperty("id").GetGuid();
        Assert.Equal(1, await NotificationCount(ownerId, secondId));
        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("IDENTITY_REVIEW_PENDING", await Code(third));
        Assert.False((await Body(passport)).GetProperty("data").GetProperty("requiresReview").GetBoolean());    // only ID cards

        var review = Assert.Single((await Body(await _client.Get("/api/v1/identity-reviews", owner))).GetProperty("data").EnumerateArray());
        Assert.Equal(secondId, review.GetProperty("id").GetGuid());
        Assert.Equal(first, review.GetProperty("previousDocumentId").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/identity-reviews/documents/{secondId}/file", owner)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/identity-reviews/documents/{first}/file", owner)).StatusCode);
    }

    [Fact]
    public async Task OwnerVerifiesANewIdCardAndTheResidentIsTold()
    {
        var (ownerId, owner) = await NewUser(UserRoles.Owner);
        var (residentId, resident) = await NewUser(UserRoles.Resident);
        await LinkResident(ownerId, residentId);
        await UploadIdCard(resident);
        var second = await UploadIdCard(resident);

        var verified = await _client.Post($"/api/v1/identity-reviews/{second}/verify", new { }, owner);
        var again = await _client.Post($"/api/v1/identity-reviews/{second}/verify", new { }, owner);

        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        Assert.Equal(IdentityDocumentStatus.Reviewed, (await Body(verified)).GetProperty("data").GetProperty("status").GetString());
        Assert.Equal("IDENTITY_NOT_PENDING", await Code(again));
        Assert.Equal(1, await NotificationCount(residentId, second));
        Assert.Equal(HttpStatusCode.Created,
            (await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", resident, PngBytes, "c3.png", "image/png", "IdCard")).StatusCode);
    }

    [Theory]
    [InlineData(" ", "MSG02")]
    [InlineData("mờ", "MSG03")]
    public async Task RejectingANewIdCardNeedsAReason(string reason, string code)
    {
        var (ownerId, owner) = await NewUser(UserRoles.Owner);
        var (residentId, resident) = await NewUser(UserRoles.Resident);
        await LinkResident(ownerId, residentId);
        await UploadIdCard(resident);
        var second = await UploadIdCard(resident);

        var invalid = await _client.Post($"/api/v1/identity-reviews/{second}/reject", new { reason }, owner);
        var rejected = await _client.Post($"/api/v1/identity-reviews/{second}/reject", new { reason = "Ảnh bị mờ, không đọc được số CCCD" }, owner);

        Assert.Equal(code, await Code(invalid));
        var data = (await Body(rejected)).GetProperty("data");
        Assert.Equal(IdentityDocumentStatus.Rejected, data.GetProperty("status").GetString());
        Assert.Equal("Ảnh bị mờ, không đọc được số CCCD", data.GetProperty("rejectReason").GetString());
        Assert.Equal(1, await NotificationCount(residentId, second));
        Assert.Equal(HttpStatusCode.Created,      // the resident can send another card after a rejection
            (await Upload(HttpMethod.Post, "/api/v1/profile/identity-documents", resident, PngBytes, "c3.png", "image/png", "IdCard")).StatusCode);
    }

    [Fact]
    public async Task OnlyTheManagingOwnerReviewsAResidentsIdCard()
    {
        var (ownerId, _) = await NewUser(UserRoles.Owner);
        var (_, stranger) = await NewUser(UserRoles.Owner);
        var (residentId, resident) = await NewUser(UserRoles.Resident);
        await LinkResident(ownerId, residentId);
        var first = await UploadIdCard(resident);
        var second = await UploadIdCard(resident);

        Assert.Empty((await Body(await _client.Get("/api/v1/identity-reviews", stranger))).GetProperty("data").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Post($"/api/v1/identity-reviews/{second}/verify", new { }, stranger)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/identity-reviews/documents/{first}/file", stranger)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Post($"/api/v1/identity-reviews/{second}/verify", new { }, resident)).StatusCode);
    }
}
