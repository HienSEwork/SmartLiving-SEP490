using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Maintenance;

/// <summary>
/// FE-14: the owner adds a technician by email only. A new technician enters their own name, phone, specialty and password from
/// a one-time link; a technician who already has an account accepts or declines in the app, so one login can work for several
/// owners. The profile belongs to the technician and is the same in every owner's roster.
/// </summary>
public sealed class TechnicianInvitationTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();
    private string _owner = string.Empty;

    public async Task InitializeAsync()
    {
        await factory.SeedAsync();
        _owner = await factory.TokenAsync(_client, MaintenanceApiFactory.OwnerEmail);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // ------------------------------------------------------------------ helpers
    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Data(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await Body(response);
        Assert.True(expected == response.StatusCode, $"Expected {expected} but got {response.StatusCode}: {body}");
        return body.GetProperty("data");
    }

    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    private static string NewEmail() => $"tho-{Guid.NewGuid():N}@invite.test";

    private static string NewPhone() => "09" + Random.Shared.Next(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture);

    /// <summary>UC-65: the owner enters only the email.</summary>
    private Task<HttpResponseMessage> Add(string email, string? token = null) =>
        _client.Post("/api/v1/technicians", new { email }, token ?? _owner);

    private Task<HttpResponseMessage> Invite(Guid technicianId, string email, string? token = null) =>
        _client.Post($"/api/v1/technicians/{technicianId}/invitation", new { email }, token ?? _owner);

    private Task<HttpResponseMessage> Preview(string token) => _client.Post("/api/v1/technician-invitations/preview", new { token });

    private Task<HttpResponseMessage> Accept(string token, string fullName = "Nguyễn Văn Thợ", string? phone = null,
        string specialty = "Electrical", string password = "Thosua123", string? confirm = null) =>
        _client.Post("/api/v1/technician-invitations/accept",
            new { token, fullName, phone = phone ?? NewPhone(), specialty, password, confirmPassword = confirm ?? password });

    private Task<HttpResponseMessage> Mine(string token) => _client.Get("/api/v1/technician-invitations/mine", token);

    private async Task<Guid> PendingInvitationId(string token) =>
        Assert.Single((await Data(await Mine(token))).EnumerateArray()).GetProperty("id").GetGuid();

    private Task<HttpResponseMessage> AcceptMine(Guid invitationId, string token, object? body = null) =>
        _client.Post($"/api/v1/technician-invitations/{invitationId}/accept", body ?? new { }, token);

    private async Task<JsonElement> RosterEntry(Guid technicianId, string? token = null) =>
        (await Data(await _client.Get("/api/v1/technicians", token ?? _owner))).EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == technicianId);

    private async Task<List<JsonElement>> OwnerInvitations(string? token = null) =>
        (await Data(await _client.Get("/api/v1/technicians/invitations", token ?? _owner))).EnumerateArray().ToList();

    /// <summary>A roster entry added before invitations worked by email only: it has no login.</summary>
    private async Task<Guid> AddOldEntry(string fullName = "Thợ cũ")
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var owner = await db.Users.SingleAsync(u => u.Email == MaintenanceApiFactory.OwnerEmail);
        var technician = new Technician(Guid.NewGuid(), owner.Id, null, fullName, NewPhone(), "Plumbing", DateTime.UtcNow);
        db.Set<Technician>().Add(technician);
        await db.SaveChangesAsync();
        return technician.Id;
    }

    // ------------------------------------------------------------------ tests
    [Fact]
    public async Task OwnerInvitesByEmailAndTheTechnicianEntersTheirOwnProfile()
    {
        var email = NewEmail();
        var invited = await Data(await Add(email), HttpStatusCode.Created);
        Assert.False(invited.GetProperty("existingAccount").GetBoolean());
        Assert.True(invited.GetProperty("emailSent").GetBoolean());
        // Nobody is on the roster yet; the owner sees the invitation waiting.
        var waiting = Assert.Single(await OwnerInvitations(), i => i.GetProperty("email").GetString() == email);
        Assert.False(waiting.GetProperty("expired").GetBoolean());

        // The public page shows who invites them, with the email masked; nothing is filled in for a new technician.
        var token = factory.Emails.LastInvitationToken(email);
        var preview = await Data(await Preview(token));
        Assert.Equal(JsonValueKind.Null, preview.GetProperty("technicianName").ValueKind);
        Assert.DoesNotContain(email, preview.GetProperty("email").GetString());
        Assert.False(string.IsNullOrEmpty(preview.GetProperty("ownerName").GetString()));

        // The technician enters the profile and chooses the password; the usual rules apply.
        Assert.Equal("MSG02", await Code(await Accept(token, fullName: " ")));
        // Name and phone follow the My profile rules (UC-08), so My profile can later be saved without changing them.
        Assert.Equal("MSG03", await Code(await Accept(token, fullName: "A")));
        Assert.Equal("MSG03", await Code(await Accept(token, fullName: "12345")));
        Assert.Equal("MSG03", await Code(await Accept(token, fullName: "Thợ <b>")));
        Assert.Equal("MSG03", await Code(await Accept(token, phone: "12ab")));
        Assert.Equal("MSG03", await Code(await Accept(token, phone: "12345678")));
        Assert.Equal("MSG02", await Code(await Accept(token, specialty: "")));
        Assert.Equal("PASSWORD_POLICY", await Code(await Accept(token, password: "short1")));
        Assert.Equal("PASSWORD_MISMATCH", await Code(await Accept(token, password: "Thosua123", confirm: "Thosua124")));
        var phone = NewPhone();
        var typed = $"{phone[..4]} {phone[4..7]}.{phone[7..]}";
        Assert.Equal(email, (await Data(await Accept(token, "  Trần   Thợ Điện ", typed, "Electrical"))).GetProperty("email").GetString());

        // The new login works, is a technician, and its profile is what they entered.
        var login = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative), new { email, password = "Thosua123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var signedIn = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("TECHNICIAN", signedIn.GetProperty("user").GetProperty("role").GetString());
        var technicianToken = signedIn.GetProperty("accessToken").GetString()!;
        var me = await Data(await _client.Get("/api/v1/technicians/me", technicianToken));
        Assert.Equal("Trần Thợ Điện", me.GetProperty("fullName").GetString());
        Assert.Equal(phone, me.GetProperty("phone").GetString());
        Assert.Equal("Electrical", me.GetProperty("specialty").GetString());
        var technicianId = Assert.Single(me.GetProperty("teams").EnumerateArray()).GetProperty("technicianId").GetGuid();

        // The roster entry was created on acceptance, linked, with the technician's profile.
        var entry = await RosterEntry(technicianId);
        Assert.Equal("Linked", entry.GetProperty("accountStatus").GetString());
        Assert.Equal("Trần Thợ Điện", entry.GetProperty("fullName").GetString());
        Assert.DoesNotContain(await OwnerInvitations(), i => i.GetProperty("email").GetString() == email);
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(token)));
        Assert.Equal("INVITATION_INVALID", await Code(await Preview(token)));
        Assert.Contains((await Data(await _client.Get("/api/v1/technicians/available", _owner))).EnumerateArray(),
            t => t.GetProperty("id").GetGuid() == technicianId);
    }

    [Fact]
    public async Task SendingAgainReplacesTheLinkAndCancellingStopsIt()
    {
        var email = NewEmail();
        await Data(await Add(email), HttpStatusCode.Created);
        var first = factory.Emails.LastInvitationToken(email);
        await Data(await Add(email), HttpStatusCode.Created);
        var second = factory.Emails.LastInvitationToken(email);
        Assert.NotEqual(first, second);
        Assert.Equal("INVITATION_INVALID", await Code(await Preview(first)));
        await Data(await Preview(second));
        var invitationId = Assert.Single(await OwnerInvitations(), i => i.GetProperty("email").GetString() == email).GetProperty("id").GetGuid();

        // Only the owner who sent it can withdraw it.
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Delete($"/api/v1/technicians/invitations/{invitationId}", otherOwner)).StatusCode);
        await Data(await _client.Delete($"/api/v1/technicians/invitations/{invitationId}", _owner));
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(second)));
        Assert.DoesNotContain(await OwnerInvitations(), i => i.GetProperty("email").GetString() == email);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Delete($"/api/v1/technicians/invitations/{invitationId}", _owner)).StatusCode);
    }

    [Fact]
    public async Task AnExpiredInvitationCannotBeUsed()
    {
        var email = NewEmail();
        await Data(await Add(email), HttpStatusCode.Created);
        var token = factory.Emails.LastInvitationToken(email);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var invitation = await db.Set<TechnicianInvitation>().SingleAsync(i => i.Email == email && i.Status == InvitationStatus.Pending);
            db.Entry(invitation).Property(i => i.ExpiresAt).CurrentValue = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        Assert.Equal("INVITATION_INVALID", await Code(await Preview(token)));
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(token)));
        Assert.True(Assert.Single(await OwnerInvitations(), i => i.GetProperty("email").GetString() == email).GetProperty("expired").GetBoolean());
    }

    [Fact]
    public async Task AnExistingTechnicianAccountAcceptsInTheAppWithItsOwnProfile()
    {
        // A resident's email cannot become a technician login (one role per account), and the email must be valid.
        Assert.Equal("EMAIL_IN_USE", await Code(await Add(await factory.CreateUserAsync(UserRoles.Resident))));
        Assert.Equal("MSG03", await Code(await Add("not-an-email")));
        Assert.Equal("MSG02", await Code(await Add(" ")));

        // A technician account is never linked by the owner: it gets an invitation in the app, without an email link.
        var technicianEmail = await factory.CreateUserAsync(UserRoles.Technician);
        var technicianToken = await factory.TokenAsync(_client, technicianEmail);
        var invited = await Data(await Add(technicianEmail), HttpStatusCode.Created);
        Assert.True(invited.GetProperty("existingAccount").GetBoolean());
        Assert.False(invited.GetProperty("emailSent").GetBoolean());
        Assert.Equal(0, factory.Emails.InvitationCount(technicianEmail));

        // The technician sees who invites them; another technician or the owner cannot answer it.
        var pending = Assert.Single((await Data(await Mine(technicianToken))).EnumerateArray());
        Assert.False(string.IsNullOrEmpty(pending.GetProperty("ownerName").GetString()));
        var invitationId = pending.GetProperty("id").GetGuid();
        var stranger = await factory.TokenAsync(_client, await factory.CreateUserAsync(UserRoles.Technician));
        Assert.Equal("INVITATION_INVALID", await Code(await AcceptMine(invitationId, stranger)));
        Assert.Equal(HttpStatusCode.Forbidden, (await AcceptMine(invitationId, _owner)).StatusCode);

        // This account has no phone or specialty yet, so they are asked once; the name is the account's own.
        Assert.Equal("MSG02", await Code(await AcceptMine(invitationId, technicianToken)));
        var phone = NewPhone();
        var joined = await Data(await AcceptMine(invitationId, technicianToken, new { phone, specialty = "Refrigeration" }));
        var technicianId = joined.GetProperty("technicianId").GetGuid();
        var entry = await RosterEntry(technicianId);
        Assert.Equal("Linked", entry.GetProperty("accountStatus").GetString());
        Assert.Equal("Test TECHNICIAN", entry.GetProperty("fullName").GetString());
        Assert.Equal(phone, entry.GetProperty("phone").GetString());
        Assert.Equal("Refrigeration", entry.GetProperty("specialty").GetString());
        Assert.Empty((await Data(await Mine(technicianToken))).EnumerateArray());
        Assert.Equal("INVITATION_INVALID", await Code(await AcceptMine(invitationId, technicianToken)));

        // Already in this owner's roster: it cannot be invited again.
        Assert.Equal("MSG04", await Code(await Add(technicianEmail)));
    }

    [Fact]
    public async Task DecliningAddsNobodyAndTheOwnerCanAskAgain()
    {
        var technicianEmail = await factory.CreateUserAsync(UserRoles.Technician);
        var technicianToken = await factory.TokenAsync(_client, technicianEmail);
        await Data(await Add(technicianEmail), HttpStatusCode.Created);
        var invitationId = await PendingInvitationId(technicianToken);

        await Data(await _client.Post($"/api/v1/technician-invitations/{invitationId}/decline", new { }, technicianToken));
        Assert.Empty((await Data(await Mine(technicianToken))).EnumerateArray());
        Assert.DoesNotContain(await OwnerInvitations(), i => i.GetProperty("email").GetString() == technicianEmail);
        Assert.Equal("INVITATION_INVALID", await Code(await AcceptMine(invitationId, technicianToken)));
        Assert.Empty((await Data(await _client.Get("/api/v1/technicians/me", technicianToken))).GetProperty("teams").EnumerateArray());

        await Data(await Add(technicianEmail), HttpStatusCode.Created);
        await PendingInvitationId(technicianToken);
    }

    [Fact]
    public async Task OneTechnicianWorksForSeveralOwnersWithOneProfile()
    {
        var technicianEmail = await factory.CreateUserAsync(UserRoles.Technician);
        var technicianToken = await factory.TokenAsync(_client, technicianEmail);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        await Data(await Add(technicianEmail), HttpStatusCode.Created);
        var mine = (await Data(await AcceptMine(await PendingInvitationId(technicianToken), technicianToken,
            new { phone = NewPhone(), specialty = "Plumbing" }))).GetProperty("technicianId").GetGuid();
        // The second owner gets the same profile: nothing is asked again.
        await Data(await Add(technicianEmail, otherOwner), HttpStatusCode.Created);
        var joined = await Data(await AcceptMine(await PendingInvitationId(technicianToken), technicianToken));
        var theirs = joined.GetProperty("technicianId").GetGuid();
        Assert.Equal(2, joined.GetProperty("profile").GetProperty("teams").GetArrayLength());
        Assert.Equal("Plumbing", (await RosterEntry(theirs, otherOwner)).GetProperty("specialty").GetString());

        // Each owner sees only their own entry.
        Assert.DoesNotContain((await Data(await _client.Get("/api/v1/technicians", _owner))).EnumerateArray(), t => t.GetProperty("id").GetGuid() == theirs);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/technicians/{theirs}", _owner)).StatusCode);

        // One availability for the technician, seen by every owner.
        await Data(await _client.Put("/api/v1/technicians/me/availability", new { availability = "Busy" }, technicianToken));
        Assert.Equal("Busy", (await RosterEntry(mine)).GetProperty("availability").GetString());
        Assert.Equal("Busy", (await RosterEntry(theirs, otherOwner)).GetProperty("availability").GetString());

        // The technician edits the account profile (UC-08) once and every owner sees the name, phone and specialty.
        Assert.Equal("MSG03", await Code(await _client.Put("/api/v1/profile",
            new { displayName = "Lê Thợ", phone = "abc", specialty = "Plumbing" }, technicianToken)));
        var profile = await Data(await _client.Put("/api/v1/profile",
            new { displayName = "Lê Thợ Nước", phone = "0912345678", specialty = "Plumbing, Electrical" }, technicianToken));
        Assert.Equal("Plumbing, Electrical", profile.GetProperty("specialty").GetString());
        foreach (var (id, token) in new[] { (mine, _owner), (theirs, otherOwner) })
        {
            var entry = await RosterEntry(id, token);
            Assert.Equal("Lê Thợ Nước", entry.GetProperty("fullName").GetString());
            Assert.Equal("0912345678", entry.GetProperty("phone").GetString());
            Assert.Equal("Plumbing, Electrical", entry.GetProperty("specialty").GetString());
        }
        // An empty specialty keeps the current one; the phone cannot be cleared while the technician is in a team.
        await Data(await _client.Put("/api/v1/profile", new { displayName = "Lê Thợ Nước", phone = "0912345678" }, technicianToken));
        Assert.Equal("Plumbing, Electrical", (await RosterEntry(mine)).GetProperty("specialty").GetString());
        Assert.Equal("Plumbing, Electrical", (await Data(await _client.Get("/api/v1/profile", technicianToken))).GetProperty("specialty").GetString());
        Assert.Equal("MSG02", await Code(await _client.Put("/api/v1/profile", new { displayName = "Lê Thợ Nước" }, technicianToken)));
        // Owners cannot edit it.
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _client.Put($"/api/v1/technicians/{mine}",
            new { fullName = "Tên khác", phone = NewPhone(), specialty = "General" }, _owner)).StatusCode);

        // Stopping the technician in one roster leaves the other owner's entry active; reactivating needs nothing else.
        await Data(await _client.Post($"/api/v1/technicians/{theirs}/status", new { status = "Inactive" }, otherOwner));
        Assert.Equal("Active", (await RosterEntry(mine)).GetProperty("status").GetString());
        var teams = (await Data(await _client.Get("/api/v1/technicians/me", technicianToken))).GetProperty("teams").EnumerateArray().ToList();
        Assert.Equal("Inactive", teams.Single(t => t.GetProperty("technicianId").GetGuid() == theirs).GetProperty("status").GetString());
        // A stopped technician is turned back on, not invited again.
        Assert.Equal("TECHNICIAN_IN_ROSTER_INACTIVE", await Code(await Add(technicianEmail, otherOwner)));
        await Data(await _client.Post($"/api/v1/technicians/{theirs}/status", new { status = "Active" }, otherOwner));
        Assert.Equal("Active", (await RosterEntry(theirs, otherOwner)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task AnOldEntryWithoutALoginIsInvitedAndKeepsItsId()
    {
        var technicianId = await AddOldEntry("Thợ cũ");
        Assert.Equal("None", (await RosterEntry(technicianId)).GetProperty("accountStatus").GetString());

        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await Invite(technicianId, NewEmail(), otherOwner)).StatusCode);
        var email = NewEmail();
        await Data(await Invite(technicianId, email));
        var entry = await RosterEntry(technicianId);
        Assert.Equal("Invited", entry.GetProperty("accountStatus").GetString());
        Assert.Equal(email, entry.GetProperty("invitedEmail").GetString());
        // Shown on the entry, not in the list of new technicians.
        Assert.DoesNotContain(await OwnerInvitations(), i => i.GetProperty("email").GetString() == email);

        // The form is filled in with what the owner had; the technician's own answers win.
        var token = factory.Emails.LastInvitationToken(email);
        Assert.Equal("Thợ cũ", (await Data(await Preview(token))).GetProperty("technicianName").GetString());
        await Data(await Accept(token, "Thợ Mới Tên Thật"));
        entry = await RosterEntry(technicianId);
        Assert.Equal("Linked", entry.GetProperty("accountStatus").GetString());
        Assert.Equal("Thợ Mới Tên Thật", entry.GetProperty("fullName").GetString());
        Assert.Equal("TECHNICIAN_ALREADY_LINKED", await Code(await Invite(technicianId, NewEmail())));
    }

    [Fact]
    public async Task DeactivatingAnOldEntryWithdrawsItsInvitation()
    {
        var technicianId = await AddOldEntry();
        var email = NewEmail();
        await Data(await Invite(technicianId, email));
        var token = factory.Emails.LastInvitationToken(email);
        await Data(await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Inactive" }, _owner));
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(token)));
        Assert.Equal("TECHNICIAN_INACTIVE", await Code(await Invite(technicianId, NewEmail())));

        // Withdrawing the invitation of an active old entry by hand.
        var another = await AddOldEntry();
        await Data(await Invite(another, NewEmail()));
        var revoked = await Data(await _client.Delete($"/api/v1/technicians/{another}/invitation", _owner));
        Assert.Equal("None", revoked.GetProperty("technician").GetProperty("accountStatus").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Delete($"/api/v1/technicians/{another}/invitation", _owner)).StatusCode);
    }

    /// <summary>
    /// Two requests at the same moment pass the checks and meet at the unique index; the in-memory test database cannot run
    /// them in parallel, so the translation of the database error is checked directly.
    /// </summary>
    [Theory]
    [InlineData("Cannot insert duplicate key row in object 'dbo.Technicians' with unique index 'UX_Technicians_OwnerId_UserId'.", "MSG04")]
    [InlineData("SQLite Error 19: 'UNIQUE constraint failed: Technicians.OwnerId, Technicians.UserId'.", "MSG04")]
    [InlineData("Cannot insert duplicate key row in object 'dbo.TechnicianInvitations' with unique index 'UX_TechnicianInvitations_PendingOwnerEmail'.", "CONCURRENCY_CONFLICT")]
    [InlineData("Violation of UNIQUE KEY constraint 'UQ_Users_Email'. Cannot insert duplicate key in object 'dbo.Users'.", "CONCURRENCY_CONFLICT")]
    public void AUniqueIndexHitAtTheSameMomentBecomesAConflictNotAServerError(string databaseMessage, string code)
    {
        var exception = new DbUpdateException("save failed", new InvalidOperationException(databaseMessage));
        Assert.True(SmartLiving.Api.Features.Technicians.TechnicianRules.IsDuplicate(exception));
        var conflict = SmartLiving.Api.Features.Technicians.TechnicianRules.Duplicate(exception);
        Assert.Equal(code, conflict.Code);
        Assert.Equal(SmartLiving.Domain.Exceptions.ErrorKind.Conflict, conflict.Kind);
        Assert.False(SmartLiving.Api.Features.Technicians.TechnicianRules.IsDuplicate(
            new DbUpdateException("save failed", new InvalidOperationException("timeout"))));
    }

    [Fact]
    public async Task InvitationStepsAreWrittenToTheAuditLog()
    {
        var email = NewEmail();
        var invitationId = (await Data(await Add(email), HttpStatusCode.Created)).GetProperty("invitation").GetProperty("id").GetGuid();
        await Data(await Accept(factory.Emails.LastInvitationToken(email)));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var technicianId = (await db.Set<TechnicianInvitation>().SingleAsync(i => i.Id == invitationId)).TechnicianId!.Value;
        Assert.Equal(["TECHNICIAN_INVITED"],
            await db.AuditLogs.Where(a => a.EntityId == invitationId.ToString()).Select(a => a.Action).ToListAsync());
        Assert.Equal(["TECHNICIAN_INVITATION_ACCEPTED"],
            await db.AuditLogs.Where(a => a.EntityId == technicianId.ToString()).Select(a => a.Action).ToListAsync());
    }
}
