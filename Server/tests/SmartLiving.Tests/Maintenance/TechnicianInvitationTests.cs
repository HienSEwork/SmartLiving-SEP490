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

/// <summary>FE-14 direction A: the owner invites a technician, who creates their own login from a one-time link.</summary>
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

    private async Task<Guid> AddTechnician(string? token = null) =>
        (await Data(await _client.Post("/api/v1/technicians",
            new { fullName = "Nguyễn Văn Thợ", phone = NewPhone(), specialty = "Electrical" }, token ?? _owner), HttpStatusCode.Created))
        .GetProperty("technician").GetProperty("id").GetGuid();

    private Task<HttpResponseMessage> Invite(Guid technicianId, string email, string? token = null) =>
        _client.Post($"/api/v1/technicians/{technicianId}/invitation", new { email }, token ?? _owner);

    private Task<HttpResponseMessage> Preview(string token) => _client.Post("/api/v1/technician-invitations/preview", new { token });

    private Task<HttpResponseMessage> Accept(string token, string password = "Thosua123", string? confirm = null) =>
        _client.Post("/api/v1/technician-invitations/accept", new { token, password, confirmPassword = confirm ?? password });

    private async Task<JsonElement> RosterEntry(Guid technicianId) =>
        (await Data(await _client.Get("/api/v1/technicians", _owner))).EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == technicianId);

    // ------------------------------------------------------------------ tests
    [Fact]
    public async Task OwnerInvitesAndTheTechnicianCreatesTheirOwnLogin()
    {
        var technicianId = await AddTechnician();
        var email = NewEmail();

        var invited = await Data(await Invite(technicianId, email));
        Assert.False(invited.GetProperty("linked").GetBoolean());
        Assert.True(invited.GetProperty("emailSent").GetBoolean());
        var entry = await RosterEntry(technicianId);
        Assert.Equal("Invited", entry.GetProperty("accountStatus").GetString());
        Assert.Equal(email, entry.GetProperty("invitedEmail").GetString());

        // The public page shows who invited whom, with the email masked.
        var token = factory.Emails.LastInvitationToken(email);
        var preview = await Data(await Preview(token));
        Assert.Equal("Nguyễn Văn Thợ", preview.GetProperty("technicianName").GetString());
        Assert.DoesNotContain(email, preview.GetProperty("email").GetString());
        Assert.False(string.IsNullOrEmpty(preview.GetProperty("ownerName").GetString()));

        // The technician chooses the password; the same rule as every other account applies.
        Assert.Equal("PASSWORD_POLICY", await Code(await Accept(token, "short1")));
        Assert.Equal("PASSWORD_MISMATCH", await Code(await Accept(token, "Thosua123", "Thosua124")));
        Assert.Equal(email, (await Data(await Accept(token))).GetProperty("email").GetString());

        // The new login works, is a technician, and the roster shows it linked; the link cannot be used twice.
        var login = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative), new { email, password = "Thosua123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var signedIn = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("TECHNICIAN", signedIn.GetProperty("user").GetProperty("role").GetString());
        var technicianToken = signedIn.GetProperty("accessToken").GetString()!;
        Assert.Equal(technicianId, (await Data(await _client.Get("/api/v1/technicians/me", technicianToken))).GetProperty("id").GetGuid());
        Assert.Equal("Linked", (await RosterEntry(technicianId)).GetProperty("accountStatus").GetString());
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(token)));
        Assert.Equal("INVITATION_INVALID", await Code(await Preview(token)));

        // Now assignable: the picker lists technicians with a login only.
        Assert.Contains((await Data(await _client.Get("/api/v1/technicians/available", _owner))).EnumerateArray(),
            t => t.GetProperty("id").GetGuid() == technicianId);
    }

    [Fact]
    public async Task SendingAgainReplacesTheLinkAndRevokingStopsIt()
    {
        var technicianId = await AddTechnician();
        var email = NewEmail();
        await Data(await Invite(technicianId, email));
        var first = factory.Emails.LastInvitationToken(email);

        await Data(await Invite(technicianId, email));
        var second = factory.Emails.LastInvitationToken(email);
        Assert.NotEqual(first, second);
        Assert.Equal("INVITATION_INVALID", await Code(await Preview(first)));
        await Data(await Preview(second));

        var revoked = await Data(await _client.Delete($"/api/v1/technicians/{technicianId}/invitation", _owner));
        Assert.Equal("None", revoked.GetProperty("technician").GetProperty("accountStatus").GetString());
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(second)));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Delete($"/api/v1/technicians/{technicianId}/invitation", _owner)).StatusCode);
    }

    [Fact]
    public async Task AnExpiredInvitationCannotBeUsed()
    {
        var technicianId = await AddTechnician();
        var email = NewEmail();
        await Data(await Invite(technicianId, email));
        var token = factory.Emails.LastInvitationToken(email);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var invitation = await db.Set<TechnicianInvitation>().SingleAsync(i => i.TechnicianId == technicianId && i.Status == InvitationStatus.Pending);
            db.Entry(invitation).Property(i => i.ExpiresAt).CurrentValue = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        Assert.Equal("INVITATION_INVALID", await Code(await Preview(token)));
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(token)));
        Assert.Equal("InvitationExpired", (await RosterEntry(technicianId)).GetProperty("accountStatus").GetString());
    }

    [Fact]
    public async Task ExistingAccountsAreLinkedOrRefusedAccordingToTheirRole()
    {
        // A resident's email cannot become a technician login (one role per account).
        var residentEmail = await factory.CreateUserAsync(UserRoles.Resident);
        Assert.Equal("EMAIL_IN_USE", await Code(await Invite(await AddTechnician(), residentEmail)));

        // A technician account not used by any roster is linked at once, without an email.
        var technicianEmail = await factory.CreateUserAsync(UserRoles.Technician);
        var technicianId = await AddTechnician();
        var linked = await Data(await Invite(technicianId, technicianEmail));
        Assert.True(linked.GetProperty("linked").GetBoolean());
        Assert.Equal("Linked", linked.GetProperty("technician").GetProperty("technician").GetProperty("accountStatus").GetString());
        Assert.Equal(0, factory.Emails.InvitationCount(technicianEmail));

        // Already linked: neither the technician nor the account can be invited again.
        Assert.Equal("TECHNICIAN_ALREADY_LINKED", await Code(await Invite(technicianId, NewEmail())));
        Assert.Equal("MSG04", await Code(await Invite(await AddTechnician(), technicianEmail)));
    }

    [Fact]
    public async Task OnlyTheOwnerOfAnActiveTechnicianCanInvite()
    {
        var technicianId = await AddTechnician();
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await Invite(technicianId, NewEmail(), otherOwner)).StatusCode);
        Assert.Equal("MSG03", await Code(await Invite(technicianId, "not-an-email")));
        Assert.Equal("MSG02", await Code(await Invite(technicianId, " ")));

        // Deactivating the technician withdraws the pending invitation, and an inactive technician cannot be invited.
        var email = NewEmail();
        await Data(await Invite(technicianId, email));
        var token = factory.Emails.LastInvitationToken(email);
        await Data(await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Inactive" }, _owner));
        Assert.Equal("INVITATION_INVALID", await Code(await Accept(token)));
        Assert.Equal("TECHNICIAN_INACTIVE", await Code(await Invite(technicianId, NewEmail())));
    }

    [Fact]
    public async Task InvitationStepsAreWrittenToTheAuditLog()
    {
        var technicianId = await AddTechnician();
        var email = NewEmail();
        await Data(await Invite(technicianId, email));
        await Data(await Accept(factory.Emails.LastInvitationToken(email)));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var actions = await db.AuditLogs.Where(a => a.EntityId == technicianId.ToString()).OrderBy(a => a.CreatedAt).Select(a => a.Action).ToListAsync();
        Assert.Equal(["TECHNICIAN_INVITED", "TECHNICIAN_INVITATION_ACCEPTED"], actions);
    }
}
