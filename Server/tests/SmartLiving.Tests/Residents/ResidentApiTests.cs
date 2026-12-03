using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.Residents;

/// <summary>
/// FE-05 add, view, update and remove residents (UC-21 … UC-24) in the owner's scope. A resident is always added
/// into a room and the record ends when they leave it, so an active resident never lives nowhere.
/// </summary>
public sealed class ResidentApiTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");
    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;
    private static async Task<string?> Field(HttpResponseMessage response) => (await Body(response)).GetProperty("field").GetString();

    private static string NewIdentity() => Random.Shared.NextInt64(100_000_000_000, 999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private async Task<string> Login(string email = "demo@smartliving.local")
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private Task<(Guid Id, string Email)> NewUser(string role) => Db(async db =>
    {
        var id = Guid.NewGuid();
        var email = $"{id:N}@example.com";
        db.Users.Add(new User(id, email, "Người dùng thử", null, role, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();
        return (id, email);
    });

    /// <summary>A two-person room B201 in a new Mini-House of the owner.</summary>
    private Task<Guid> Room(Guid? ownerId = null) => Db(async db =>
    {
        var houseId = Guid.NewGuid();
        db.MiniHouses.Add(new MiniHouse(houseId, ownerId ?? DatabaseInitializer.DemoIds.Owner, $"Nhà trọ {houseId:N}",
            "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ", null, null, DateTime.UtcNow));
        var room = new Room(Guid.NewGuid(), houseId, "B201", 2, 22m, 3_000_000m, 2, DateTime.UtcNow);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room.Id;
    });

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    /// <param name="email">The resident's email; a new one by default, empty for none.</param>
    private async Task<HttpResponseMessage> Create(string token, string? identityNo = null, string fullName = "Nguyễn Thị Hồng",
        string? phone = "0912345678", string? accountEmail = null, string? gender = "Female", Guid? roomId = null,
        string? checkInDate = "2026-11-01", bool isRepresentative = false, string? email = null) =>
        await _client.Post("/api/v1/residents", new { fullName, identityNo = identityNo ?? NewIdentity(), phone,
            email = email ?? NewEmail(), dateOfBirth = "2003-05-12", gender, hometownAddress = "Vĩnh Long",
            emergencyContactName = "Nguyễn Văn Bình", emergencyContactPhone = "0987654321", accountEmail,
            roomId = roomId ?? await Room(), checkInDate, isRepresentative }, token);

    private async Task<Guid> NewResident(string token, string? identityNo = null, Guid? roomId = null, string? email = null)
    {
        using var response = await Create(token, identityNo, roomId: roomId, email: email);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Data(response)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> Detail(Guid id, string token) => await Data(await _client.Get($"/api/v1/residents/{id}", token));

    private async Task<HttpResponseMessage> Delete(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task OwnerAddsAResidentIntoARoomThenViewsUpdatesAndRemovesThem()
    {
        var token = await Login();
        var identity = NewIdentity();
        using var created = await Create(token, $" {identity} ", "  Nguyễn Thị Hồng  ");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var resident = await Data(created);
        var id = resident.GetProperty("id").GetGuid();
        Assert.Equal("Nguyễn Thị Hồng", resident.GetProperty("fullName").GetString());
        Assert.Equal(identity, resident.GetProperty("identityNo").GetString());
        Assert.Equal("Active", resident.GetProperty("status").GetString());
        // Added straight into the room, waiting for check-in; the first person of an empty room represents it.
        Assert.Equal("B201", resident.GetProperty("currentRoomCode").GetString());
        Assert.Equal("Assigned", resident.GetProperty("occupancyStatus").GetString());
        var stay = Assert.Single((await Detail(id, token)).GetProperty("stays").EnumerateArray());
        Assert.True(stay.GetProperty("isRepresentative").GetBoolean());

        var listed = await Data(await _client.Get($"/api/v1/residents?search={identity}", token));
        Assert.Equal(id, Assert.Single(listed.EnumerateArray()).GetProperty("id").GetGuid());

        using var updated = await _client.Put($"/api/v1/residents/{id}", new { fullName = "Nguyễn Thị Hồng Nhung", identityNo = identity, phone = "+84912345678" }, token);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Nguyễn Thị Hồng Nhung", (await Data(updated)).GetProperty("fullName").GetString());

        // Not moved in yet: removal also releases the waiting room.
        using var removed = await Delete($"/api/v1/residents/{id}", token);
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        var inactive = await Data(removed);
        Assert.Equal("Inactive", inactive.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, inactive.GetProperty("currentRoomCode").ValueKind);

        // The record stays readable but can no longer be edited, removed again or given a room.
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/residents/{id}", token)).StatusCode);
        using var editInactive = await _client.Put($"/api/v1/residents/{id}", new { fullName = "X", identityNo = identity }, token);
        Assert.Equal("RESIDENT_INACTIVE", await Code(editInactive));
        Assert.Equal("RESIDENT_ALREADY_INACTIVE", await Code(await Delete($"/api/v1/residents/{id}", token)));
        using var assign = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = await Room(), residentId = id, checkInDate = "2026-11-01", isRepresentative = false }, token);
        Assert.Equal(HttpStatusCode.Conflict, assign.StatusCode);
        Assert.Equal("RESIDENT_INACTIVE", await Code(assign));
    }

    [Theory]
    [InlineData("", "001203000111", "0912345678", "Female", "MSG02", "fullName")]
    [InlineData("Lê Văn An", "", "0912345678", "Female", "MSG02", "identityNo")]
    [InlineData("Lê Văn An", "12345", "0912345678", "Female", "MSG03", "identityNo")]
    [InlineData("Lê Văn An", "001203000112", "12345", "Female", "MSG03", "phone")]
    [InlineData("Lê Văn An", "001203000113", "0912345678", "Unknown", "MSG03", "gender")]
    public async Task InvalidInputIsRejectedWithTheField(string fullName, string identityNo, string phone, string gender, string code, string field)
    {
        var token = await Login();
        using var response = await Create(token, identityNo, fullName, phone, gender: gender);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await Body(response);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Equal(field, body.GetProperty("field").GetString());
    }

    [Fact]
    public async Task AResidentCannotBeAddedWithoutAUsableRoom()
    {
        var token = await Login();

        using var noRoom = await Create(token, roomId: Guid.Empty);
        Assert.Equal(HttpStatusCode.BadRequest, noRoom.StatusCode);
        Assert.Equal("roomId", await Field(noRoom));
        using var noDate = await Create(token, checkInDate: null);
        Assert.Equal(HttpStatusCode.BadRequest, noDate.StatusCode);
        Assert.Equal("checkInDate", await Field(noDate));

        var (otherOwner, _) = await NewUser(UserRoles.Owner);
        using var theirRoom = await Create(token, roomId: await Room(otherOwner));
        Assert.Equal(HttpStatusCode.Forbidden, theirRoom.StatusCode);
        Assert.Equal("ROOM_ACCESS_DENIED", await Code(theirRoom));

        // A two-person room takes two residents and only one representative.
        var room = await Room();
        await NewResident(token, roomId: room);
        using var secondRepresentative = await Create(token, roomId: room, isRepresentative: true);
        Assert.Equal("REPRESENTATIVE_ALREADY_EXISTS", await Code(secondRepresentative));
        await NewResident(token, roomId: room);
        using var full = await Create(token, roomId: room);
        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        Assert.Equal("ROOM_CAPACITY_EXCEEDED", await Code(full));

        var rooms = await Data(await _client.Get("/api/v1/residents/rooms", token));
        var listed = Assert.Single(rooms.EnumerateArray(), r => r.GetProperty("roomId").GetGuid() == room);
        Assert.Equal(2, listed.GetProperty("occupants").GetInt32());
        Assert.True(listed.GetProperty("hasRepresentative").GetBoolean());
    }

    [Fact]
    public async Task ARoomUnderRepairIsNotOfferedToNewResidents()
    {
        var token = await Login();
        var room = await Room();
        await Db(async db =>
        {
            (await db.Rooms.FindAsync(room))!.SetStatus(RoomStatus.Maintenance, DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });

        var rooms = await Data(await _client.Get("/api/v1/residents/rooms", token));
        Assert.DoesNotContain(rooms.EnumerateArray(), r => r.GetProperty("roomId").GetGuid() == room);
        using var refused = await Create(token, roomId: room);
        Assert.Equal("ROOM_UNDER_MAINTENANCE", await Code(refused));
    }

    [Fact]
    public async Task IdentityNumberIsUniquePerOwnerAndAFormerTenantComesBack()
    {
        var token = await Login();
        var identity = NewIdentity();
        var email = NewEmail();
        var first = await NewResident(token, identity, email: email);

        using var duplicate = await Create(token, identity);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var body = await Body(duplicate);
        Assert.Equal("MSG04", body.GetProperty("code").GetString());
        Assert.Equal("identityNo", body.GetProperty("field").GetString());

        var second = await NewResident(token);
        using var takeOver = await _client.Put($"/api/v1/residents/{second}", new { fullName = "Trần Văn Nam", identityNo = identity }, token);
        Assert.Equal("MSG04", await Code(takeOver));

        // A removed resident who rents again keeps one record with the earlier history.
        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/residents/{first}", token)).StatusCode);
        // They keep their sign-in: another email is refused, the same one carries on without a new password.
        using var otherEmail = await Create(token, identity);
        Assert.Equal("RESIDENT_HAS_ACCOUNT", await Code(otherEmail));
        using var back = await Create(token, identity, "Nguyễn Thị Hồng Nhung", email: email);
        Assert.Equal(HttpStatusCode.Created, back.StatusCode);
        var returned = await Data(back);
        Assert.Equal(first, returned.GetProperty("id").GetGuid());
        Assert.Equal("Active", returned.GetProperty("status").GetString());
        Assert.Equal("Nguyễn Thị Hồng Nhung", returned.GetProperty("fullName").GetString());
        Assert.Equal("Linked", returned.GetProperty("accountLinkStatus").GetString());
        Assert.Equal(JsonValueKind.Null, returned.GetProperty("issuedAccount").ValueKind);
    }

    [Fact]
    public async Task AddingAResidentCreatesTheirSignInWithATemporaryPassword()
    {
        var token = await Login();
        var email = NewEmail();
        using var created = await Create(token, email: $" {email.ToUpperInvariant()} ");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var resident = await Data(created);
        Assert.Equal("Linked", resident.GetProperty("accountLinkStatus").GetString());
        Assert.Equal(email, resident.GetProperty("accountEmail").GetString());
        var issued = resident.GetProperty("issuedAccount");
        Assert.Equal(email, issued.GetProperty("email").GetString());
        Assert.True(issued.GetProperty("emailSent").GetBoolean());
        var temporary = issued.GetProperty("temporaryPassword").GetString()!;
        Assert.Equal(10, temporary.Length);
        // Shown once: reading the resident again never returns it.
        var detail = (await Detail(resident.GetProperty("id").GetGuid(), token)).GetProperty("resident");
        Assert.Equal(JsonValueKind.Null, detail.GetProperty("issuedAccount").ValueKind);

        // The resident signs in at once, but may only choose their own password first.
        using var login = await _client.Post("/api/v1/auth/login", new { email, password = temporary });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var session = await Data(login);
        Assert.Equal("RESIDENT", session.GetProperty("user").GetProperty("role").GetString());
        Assert.True(session.GetProperty("user").GetProperty("mustChangePassword").GetBoolean());
        var limited = session.GetProperty("accessToken").GetString()!;
        using var blocked = await _client.Get("/api/v1/me/home", limited);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Equal("PASSWORD_CHANGE_REQUIRED", await Code(blocked));
        Assert.Equal(HttpStatusCode.OK, (await _client.Get("/api/v1/auth/me", limited)).StatusCode);

        using var changed = await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = temporary, newPassword = "MatKhauMoi2026", confirmPassword = "MatKhauMoi2026" }, limited);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var fresh = await Data(changed);
        Assert.False(fresh.GetProperty("user").GetProperty("mustChangePassword").GetBoolean());
        var home = await Data(await _client.Get("/api/v1/me/home", fresh.GetProperty("accessToken").GetString()!));
        Assert.Equal("B201", home.GetProperty("roomCode").GetString());
        using var old = await _client.Post("/api/v1/auth/login", new { email, password = temporary });
        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
    }

    [Fact]
    public async Task ASignInEmailIsRequiredAndAResidentKeepsOneAccount()
    {
        var token = await Login();
        using var none = await Create(token, email: "");
        Assert.Equal(HttpStatusCode.BadRequest, none.StatusCode);
        Assert.Equal("accountEmail", await Field(none));

        var identity = NewIdentity();
        var email = NewEmail();
        var id = await NewResident(token, identity, email: email);
        using var mistyped = await _client.Put($"/api/v1/residents/{id}",
            new { fullName = "Nguyễn Thị Hồng", identityNo = identity, accountEmail = NewEmail() }, token);
        Assert.Equal(HttpStatusCode.Conflict, mistyped.StatusCode);
        Assert.Equal("RESIDENT_HAS_ACCOUNT", await Code(mistyped));
        using var same = await _client.Put($"/api/v1/residents/{id}",
            new { fullName = "Nguyễn Thị Hồng", identityNo = identity, accountEmail = email }, token);
        Assert.Equal(JsonValueKind.Null, (await Data(same)).GetProperty("issuedAccount").ValueKind);
    }

    [Fact]
    public async Task EditingAResidentWithoutAnAccountCreatesOne()
    {
        var token = await Login();
        var identity = NewIdentity();
        var id = Guid.NewGuid();
        await Db(async db =>
        {
            db.Set<Resident>().Add(new Resident(id, DatabaseInitializer.DemoIds.Owner, null, "Lê Văn Cũ", identity, null, null, null, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });

        var email = NewEmail();
        using var saved = await _client.Put($"/api/v1/residents/{id}", new { fullName = "Lê Văn Cũ", identityNo = identity, accountEmail = email }, token);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var data = await Data(saved);
        Assert.Equal("Linked", data.GetProperty("accountLinkStatus").GetString());
        Assert.Equal(email, data.GetProperty("issuedAccount").GetProperty("email").GetString());
    }

    [Fact]
    public async Task AnotherOwnerMayRecordTheSamePerson()
    {
        var token = await Login();
        var identity = NewIdentity();
        var mine = await NewResident(token, identity);

        var (otherOwner, otherEmail) = await NewUser(UserRoles.Owner);
        using var theirs = await Create(await Login(otherEmail), identity, roomId: await Room(otherOwner));
        Assert.Equal(HttpStatusCode.Created, theirs.StatusCode);
        Assert.NotEqual(mine, (await Data(theirs)).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task AResidentAppAccountCanBeLinkedOnce()
    {
        var token = await Login();
        var (accountId, accountEmail) = await NewUser(UserRoles.Resident);

        var identity = NewIdentity();
        using var linked = await Create(token, identity, accountEmail: accountEmail.ToUpperInvariant());
        Assert.Equal(HttpStatusCode.Created, linked.StatusCode);
        var data = await Data(linked);
        var residentId = data.GetProperty("id").GetGuid();
        // BR-05 / BR-09: naming the account only asks its holder; nothing is shared until they accept.
        Assert.Equal(JsonValueKind.Null, data.GetProperty("userId").ValueKind);
        Assert.Equal("Pending", data.GetProperty("accountLinkStatus").GetString());
        Assert.Equal(accountEmail, data.GetProperty("accountEmail").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("issuedAccount").ValueKind);   // never a password for an existing account

        using var again = await Create(token, accountEmail: accountEmail);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("accountEmail", await Field(again));

        using var notAResident = await Create(token, accountEmail: "demo@smartliving.local");
        Assert.Equal(HttpStatusCode.BadRequest, notAResident.StatusCode);
        Assert.Equal("accountEmail", await Field(notAResident));

        var resident = await Login(accountEmail);
        Assert.Null((await Data(await _client.Get("/api/v1/me/home", resident))).GetProperty("roomCode").GetString());
        var request = Assert.Single((await Data(await _client.Get("/api/v1/me/account-links", resident))).EnumerateArray());
        Assert.Equal(residentId, request.GetProperty("residentId").GetGuid());
        Assert.Equal("Pending", request.GetProperty("status").GetString());
        Assert.Equal("B201", request.GetProperty("roomCode").GetString());
        Assert.EndsWith(identity[^4..], request.GetProperty("maskedIdentityNo").GetString());
        Assert.DoesNotContain(identity[..8], request.GetProperty("maskedIdentityNo").GetString());

        // The owner cannot answer for the account holder.
        using var byOwner = await _client.Post($"/api/v1/me/account-links/{residentId}/accept", new { }, token);
        Assert.Equal(HttpStatusCode.Forbidden, byOwner.StatusCode);

        using var accepted = await _client.Post($"/api/v1/me/account-links/{residentId}/accept", new { }, resident);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal("Linked", (await Data(accepted)).GetProperty("status").GetString());
        var detail = (await Detail(residentId, token)).GetProperty("resident");
        Assert.Equal(accountId, detail.GetProperty("userId").GetGuid());
        Assert.Equal("Linked", detail.GetProperty("accountLinkStatus").GetString());
        Assert.Equal("B201", (await Data(await _client.Get("/api/v1/me/home", resident))).GetProperty("roomCode").GetString());

        // Saving the resident again with the same account keeps the accepted link.
        using var saved = await _client.Put($"/api/v1/residents/{residentId}", new { fullName = "Nguyễn Thị Hồng", identityNo = identity, accountEmail }, token);
        Assert.Equal("Linked", (await Data(saved)).GetProperty("accountLinkStatus").GetString());

        // The holder can remove the link later; the tenancy stays with the owner.
        using var removed = await Delete($"/api/v1/me/account-links/{residentId}", resident);
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        var unlinked = (await Detail(residentId, token)).GetProperty("resident");
        Assert.Equal(JsonValueKind.Null, unlinked.GetProperty("userId").ValueKind);
        Assert.Equal("Active", unlinked.GetProperty("status").GetString());
        Assert.Null((await Data(await _client.Get("/api/v1/me/home", resident))).GetProperty("roomCode").GetString());
    }

    [Theory]
    [InlineData("c1234567", HttpStatusCode.Created)]       // foreign tenant's passport, stored upper-case
    [InlineData("B12345678", HttpStatusCode.Created)]
    [InlineData("12345678", HttpStatusCode.BadRequest)]    // 8 digits: neither CCCD/CMND nor a passport
    [InlineData("ABC", HttpStatusCode.BadRequest)]
    public async Task APassportNumberIsAcceptedForAForeignTenant(string number, HttpStatusCode expected)
    {
        var token = await Login();
        var identity = number.Length > 3 && char.IsLetter(number[0]) ? number[..1] + Random.Shared.Next(1_000_000, 9_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture) : number;
        using var created = await Create(token, identity);
        Assert.Equal(expected, created.StatusCode);
        if (expected == HttpStatusCode.Created)
        {
            Assert.Equal(identity.ToUpperInvariant(), (await Data(created)).GetProperty("identityNo").GetString());
        }
    }

    [Fact]
    public async Task AnAccountHolderCanRefuseALinkFromAnOwnerTheyDoNotKnow()
    {
        var token = await Login();
        var (_, accountEmail) = await NewUser(UserRoles.Resident);
        var residentId = (await Data(await Create(token, accountEmail: accountEmail))).GetProperty("id").GetGuid();
        var resident = await Login(accountEmail);

        var notices = await Data(await _client.Get("/api/v1/notifications", resident));
        Assert.Contains(notices.EnumerateArray(), n => n.GetProperty("title").GetString() == "Yêu cầu liên kết tài khoản cư dân");

        using var declined = await _client.Post($"/api/v1/me/account-links/{residentId}/decline", new { }, resident);
        Assert.Equal(HttpStatusCode.OK, declined.StatusCode);
        Assert.Empty((await Data(await _client.Get("/api/v1/me/account-links", resident))).EnumerateArray());
        var record = (await Detail(residentId, token)).GetProperty("resident");
        Assert.Equal(JsonValueKind.Null, record.GetProperty("accountLinkStatus").ValueKind);
        Assert.Equal(JsonValueKind.Null, record.GetProperty("accountEmail").ValueKind);

        // Nothing is left to accept.
        using var late = await _client.Post($"/api/v1/me/account-links/{residentId}/accept", new { }, resident);
        Assert.Equal(HttpStatusCode.NotFound, late.StatusCode);
    }

    [Fact]
    public async Task ARentingResidentLeavesThroughCheckOut()
    {
        var token = await Login();
        var room = await Room();
        var id = await NewResident(token, roomId: room);
        var occupancy = (await Detail(id, token)).GetProperty("stays")[0].GetProperty("occupancyId").GetGuid();

        using var contract = await _client.Post("/api/v1/contracts", new { roomId = room, residentId = id, startDate = "2026-11-01",
            endDate = "2027-10-31", monthlyRent = 3_000_000m, depositAmount = 3_000_000m, paymentDueDay = 5 }, token);
        var contractId = (await Data(contract)).GetProperty("id").GetGuid();
        Assert.Equal("Draft", (await Detail(id, token)).GetProperty("resident").GetProperty("contractStatus").GetString());
        Assert.Equal("RESIDENT_HAS_CONTRACT", await Code(await Delete($"/api/v1/residents/{id}", token)));

        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/contracts/{contractId}/activate",
            new { depositAmount = 3_000_000m, depositReceivedOn = "2026-10-20", paymentMethod = "Cash" }, token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/occupancies/{occupancy}/check-in", new { checkInDate = "2026-11-01" }, token)).StatusCode);
        Assert.Equal("RESIDENT_HAS_OCCUPANCY", await Code(await Delete($"/api/v1/residents/{id}", token)));

        // Leaving the room ends the resident record; the stay stays in the history.
        Assert.Equal(HttpStatusCode.OK, (await _client.Post($"/api/v1/occupancies/{occupancy}/check-out", new { checkOutDate = "2027-10-31" }, token)).StatusCode);
        var detail = await Detail(id, token);
        Assert.Equal("Inactive", detail.GetProperty("resident").GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, detail.GetProperty("resident").GetProperty("currentRoomCode").ValueKind);
        Assert.Equal("CheckedOut", Assert.Single(detail.GetProperty("stays").EnumerateArray()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task CancellingTheWaitingRoomEndsTheResident()
    {
        var token = await Login();
        var id = await NewResident(token);
        var occupancy = (await Detail(id, token)).GetProperty("stays")[0].GetProperty("occupancyId").GetGuid();

        Assert.Equal(HttpStatusCode.OK, (await Delete($"/api/v1/occupancies/{occupancy}", token)).StatusCode);
        Assert.Equal("Inactive", (await Detail(id, token)).GetProperty("resident").GetProperty("status").GetString());
    }

    [Fact]
    public async Task OwnersSeeAndManageOnlyTheirOwnResidents()
    {
        var token = await Login();
        var (otherOwner, otherEmail) = await NewUser(UserRoles.Owner);
        var theirs = await NewResident(await Login(otherEmail), roomId: await Room(otherOwner));

        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get($"/api/v1/residents/{theirs}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Put($"/api/v1/residents/{theirs}", new { fullName = "X", identityNo = NewIdentity() }, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete($"/api/v1/residents/{theirs}", token)).StatusCode);
        var mine = await Data(await _client.Get("/api/v1/residents", token));
        Assert.DoesNotContain(mine.EnumerateArray(), r => r.GetProperty("id").GetGuid() == theirs);

        // BR-19: another owner's resident cannot be put in my room either.
        using var assign = await _client.Post("/api/v1/occupancies/assign",
            new { roomId = await Room(), residentId = theirs, checkInDate = "2026-11-01", isRepresentative = false }, token);
        Assert.Equal(HttpStatusCode.Forbidden, assign.StatusCode);
        Assert.Equal("RESIDENT_ACCESS_DENIED", await Code(assign));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/residents/{Guid.NewGuid()}", token)).StatusCode);
    }

    [Theory]
    [InlineData("admin@smartliving.local")]
    [InlineData("resident@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    public async Task OnlyOwnersUseResidentRoutes(string email)
    {
        var token = await Login(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/residents", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/residents/rooms", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Create(token)).StatusCode);
    }

    [Fact]
    public async Task AnonymousRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/residents")).StatusCode);
}
