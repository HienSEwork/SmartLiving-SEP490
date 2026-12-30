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
/// BR-38: a resident who pays part of a repair agrees before it starts, and confirms a cost assessed above what they agreed.
/// </summary>
public sealed class MaintenanceCostConsentTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();
    private string _owner = string.Empty;
    private string _resident = string.Empty;

    public async Task InitializeAsync()
    {
        await factory.SeedAsync();
        _owner = await factory.TokenAsync(_client, MaintenanceApiFactory.OwnerEmail);
        _resident = await factory.TokenAsync(_client, MaintenanceApiFactory.ResidentEmail);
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

    private static Guid Id(JsonElement element, string property = "id") => element.GetProperty(property).GetGuid();

    private static string Str(JsonElement element, string property) => element.GetProperty(property).GetString()!;

    /// <summary>Request reported by the resident, assigned with a required quote and accepted by a new technician.</summary>
    private async Task<(Guid RequestId, Guid TaskId, Guid AssignmentId, string Technician)> AcceptedTask(string title)
    {
        var created = await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, new Dictionary<string, string?>
        {
            ["category"] = "AirConditioner", ["title"] = title, ["description"] = "Máy lạnh chảy nước.", ["priority"] = "Medium",
        }, 1), HttpStatusCode.Created);
        var requestId = Id(created);
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var token = await factory.TokenAsync(_client, email);
        // FE-14: the owner invites the account by email and the technician accepts after signing in.
        await Data(await _client.Post("/api/v1/technicians", new { email }, _owner), HttpStatusCode.Created);
        var invitation = (await Data(await _client.Get("/api/v1/technician-invitations/mine", token))).EnumerateArray().First();
        var technicianId = (await Data(await _client.Post($"/api/v1/technician-invitations/{invitation.GetProperty("id").GetGuid()}/accept",
            new { phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), specialty = "Electrical" }, token))).GetProperty("technicianId").GetGuid();
        var assigned = await Data(await _client.Post($"/api/v1/maintenance/requests/{requestId}/assign",
            new { technicianId, quoteRequired = true }, _owner));
        var taskId = Id(assigned.GetProperty("currentAssignment"), "taskId");
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, token));
        return (requestId, taskId, Id(assigned.GetProperty("currentAssignment")), token);
    }

    /// <summary>The technician quotes 150.000 + 100.000 đ; returns the quote id.</summary>
    private async Task<Guid> Quote(Guid taskId, string technician, Guid requestId)
    {
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/quote",
            new { materialCost = 150000, laborCost = 100000, note = "Thay ống thoát nước." }, technician));
        var detail = await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _owner));
        return Id(detail.GetProperty("quotes").EnumerateArray().Last());
    }

    private Task<HttpResponseMessage> Approve(Guid quoteId, string costParty, decimal? residentShare = null, bool proceedNow = false) =>
        _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision",
            new { decision = "Approve", costParty, residentShare, proceedNow }, _owner);

    private Task<HttpResponseMessage> AnswerQuote(Guid quoteId, string decision, string? note = null, decimal? residentShare = null,
        string? token = null) =>
        _client.Post($"/api/v1/maintenance/quotes/{quoteId}/resident-response", new { decision, note, residentShare }, token ?? _resident);

    private Task<HttpResponseMessage> ResolveQuote(Guid quoteId, string action, string? costParty = null, decimal? residentShare = null,
        string? token = null) =>
        _client.Post($"/api/v1/maintenance/quotes/{quoteId}/cost-share", new { action, costParty, residentShare }, token ?? _owner);

    private Task<HttpResponseMessage> Progress(Guid taskId, string technician) =>
        _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Bắt đầu sửa." }, 0);

    private Task<HttpResponseMessage> Complete(Guid taskId, string technician) =>
        _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician, new Dictionary<string, string?>
        {
            ["outcome"] = "Success", ["result"] = "Đã thay ống, hết chảy nước.",
        }, 1);

    private Task<HttpResponseMessage> Assess(Guid requestId, string costParty, decimal? residentShare = null, string? note = "Ống gãy do va đập.") =>
        _client.Post($"/api/v1/maintenance/history/{requestId}/assessment", new { costParty, residentShare, note }, _owner);

    private Task<HttpResponseMessage> AnswerAssessment(Guid requestId, string decision, string? note = null, string? token = null) =>
        _client.Post($"/api/v1/maintenance/history/{requestId}/assessment/resident-response", new { decision, note }, token ?? _resident);

    private Task<HttpResponseMessage> CloseUnagreed(Guid requestId, string? token = null) =>
        _client.Post($"/api/v1/maintenance/history/{requestId}/assessment/close", new { note = "Trao đổi trực tiếp." }, token ?? _owner);

    private async Task<JsonElement> ResidentQuote(Guid requestId) =>
        (await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _resident))).GetProperty("quotes").EnumerateArray().Single();

    /// <summary>Moves a waiting time back, as if the resident had not answered for just over a day.</summary>
    private async Task Age<T>(Guid id, string property) where T : class
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entity = await db.Set<T>().FindAsync(id);
        var entry = db.Entry(entity!);
        entry.Property(property).CurrentValue = DateTime.UtcNow.AddHours(-25);
        await db.SaveChangesAsync();
    }

    private async Task<Guid> AssessmentId(Guid requestId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        return (await db.Set<MaintenanceAssessment>().SingleAsync(a => a.RequestId == requestId)).Id;
    }

    [Fact]
    public async Task ChargingTheResidentMoreThanTheQuoteShareNeedsAReason()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Đổi người chịu chi phí");
        await Data(await Approve(await Quote(taskId, technician, requestId), "Owner"));
        await Data(await Complete(taskId, technician));

        Assert.Equal("MSG02", await Code(await Assess(requestId, "Resident", note: null)));
        Assert.Equal("MSG02", await Code(await Assess(requestId, "Shared", 50000, note: " ")));
        var assessed = await Data(await Assess(requestId, "Resident", note: "Ống gãy do va đập."));
        Assert.Equal("Awaiting", Str(assessed.GetProperty("assessment"), "shareStatus"));
        // The resident reads the reason before answering.
        var seen = await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _resident));
        Assert.Equal("Ống gãy do va đập.", Str(seen.GetProperty("assessment"), "note"));
    }

    [Fact]
    public async Task TheTaskListSaysWhenAQuoteHasToBeSent()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Cần báo giá");
        async Task<bool> NeedsQuote() =>
            (await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician))).EnumerateArray()
                .Single(t => Id(t) == taskId).GetProperty("needsQuote").GetBoolean();

        Assert.True(await NeedsQuote());
        var quoteId = await Quote(taskId, technician, requestId);
        Assert.False(await NeedsQuote());
        await Data(await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision", new { decision = "Reject", note = "Giá cao." }, _owner));
        Assert.True(await NeedsQuote());
        await Data(await Approve(await Quote(taskId, technician, requestId), "Owner"));
        Assert.False(await NeedsQuote());
    }

    [Fact]
    public async Task KeepingTheQuoteShareNeedsNoReason()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Giữ đúng phần đã đồng ý");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Shared", 100000));
        await Data(await AnswerQuote(quoteId, "Agree"));
        await Data(await Complete(taskId, technician));

        await Data(await Assess(requestId, "Shared", 100000, note: null));
    }

    // ------------------------------------------------------------------ lapsed quotes and decisions at the same moment
    [Fact]
    public async Task AWaitingQuoteLapsesWhenTheTechnicianReportsTheRepairFailed()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Báo giá treo khi sửa không được");
        var quoteId = await Quote(taskId, technician, requestId);

        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician, new Dictionary<string, string?>
        {
            ["outcome"] = "Failed", ["failureCode"] = "Other", ["result"] = "Đã kiểm tra.", ["failureReason"] = "Không có linh kiện.",
        }, 0));

        var listed = (await Data(await _client.Get("/api/v1/maintenance/board", _owner))).EnumerateArray().Single(r => Id(r) == requestId);
        Assert.False(listed.GetProperty("hasPendingQuote").GetBoolean());
        Assert.Equal("INVALID_STATUS", await Code(await Approve(quoteId, "Resident")));
        Assert.Equal(QuoteStatus.Cancelled, await QuoteStatusOf(quoteId));
    }

    [Fact]
    public async Task ASecondDecisionMadeFromTheSameOldQuoteIsRefused()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Hai người duyệt cùng lúc");
        var quoteId = await Quote(taskId, technician, requestId);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var stale = (await db.Set<MaintenanceQuote>().FindAsync(quoteId))!;   // read before the other decision
        await Data(await Approve(quoteId, "Owner"));

        stale.Decide(false, "Giá cao.", stale.SubmittedBy, DateTime.UtcNow);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        Assert.Equal(QuoteStatus.Approved, await QuoteStatusOf(quoteId));
    }

    [Fact]
    public async Task AQuoteDecisionCountsAsAChangeOfTheRequest()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Duyệt giá làm đổi yêu cầu");
        var quoteId = await Quote(taskId, technician, requestId);
        var before = await UpdatedAt(requestId);
        await Data(await Approve(quoteId, "Owner"));
        Assert.True(await UpdatedAt(requestId) > before);   // SQL Server gives the row a new RowVersion
    }

    private async Task<string> QuoteStatusOf(Guid quoteId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        return (await db.Set<MaintenanceQuote>().AsNoTracking().SingleAsync(q => q.Id == quoteId)).Status;
    }

    private async Task<DateTime> UpdatedAt(Guid requestId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        return (await db.Set<MaintenanceRequest>().AsNoTracking().SingleAsync(r => r.Id == requestId)).UpdatedAt;
    }

    // ------------------------------------------------------------------ history dates
    [Fact]
    public async Task HistoryDatesAreVietnamDays()
    {
        // 18:30 UTC on 9 March is 01:30 on 10 March in Vietnam.
        var created = await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, new Dictionary<string, string?>
        {
            ["category"] = "Electrical", ["title"] = "Báo lúc rạng sáng", ["description"] = "Mất điện.", ["priority"] = "Medium",
        }, 1), HttpStatusCode.Created);
        var id = Id(created);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var request = await db.Set<MaintenanceRequest>().SingleAsync(r => r.Id == id);
            db.Entry(request).Property(r => r.CreatedAt).CurrentValue = new DateTime(2026, 3, 9, 18, 30, 0, DateTimeKind.Utc);
            await db.SaveChangesAsync();
        }

        async Task<bool> Listed(string day) =>
            (await Data(await _client.Get($"/api/v1/maintenance/history?from={day}&to={day}", _owner))).EnumerateArray().Any(r => Id(r) == id);
        Assert.True(await Listed("2026-03-10"));
        Assert.False(await Listed("2026-03-09"));
    }

    // ------------------------------------------------------------------ before the repair
    [Fact]
    public async Task AResidentShareMustBeAgreedBeforeTheTechnicianStarts()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Cư dân đồng ý trước khi sửa");
        var quoteId = await Quote(taskId, technician, requestId);

        var approved = await Data(await Approve(quoteId, "Shared", 100000));
        var quote = approved.GetProperty("quotes").EnumerateArray().Single(q => Id(q) == quoteId);
        Assert.Equal(ResidentConsent.Pending, Str(quote, "residentConsent"));
        Assert.Equal(100000m, quote.GetProperty("residentShare").GetDecimal());

        // The technician's list says why the work is blocked.
        var mine = (await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician))).EnumerateArray().Single(x => Id(x) == taskId);
        Assert.True(mine.GetProperty("awaitingResident").GetBoolean());

        // The technician waits; the resident sees the quote (but not the owner's decision note).
        Assert.Equal("RESIDENT_CONSENT_PENDING", await Code(await Progress(taskId, technician)));
        Assert.Equal("RESIDENT_CONSENT_PENDING", await Code(await Complete(taskId, technician)));
        var seen = await ResidentQuote(requestId);
        Assert.Equal(ResidentConsent.Pending, Str(seen, "residentConsent"));
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("decisionNote").ValueKind);
        var row = (await Data(await _client.Get("/api/v1/maintenance/requests", _owner))).EnumerateArray().Single(r => Id(r) == requestId);
        Assert.Equal("WaitingResident", Str(row, "costConsent"));

        // The amount the resident saw must still be the current one.
        Assert.Equal("COST_CHANGED", await Code(await AnswerQuote(quoteId, "Agree", residentShare: 90000)));
        var agreed = await Data(await AnswerQuote(quoteId, "Agree", residentShare: 100000));
        Assert.Contains(agreed.GetProperty("timeline").EnumerateArray(), e => Str(e, "action") == MaintenanceEventAction.ResidentAgreed);
        Assert.Equal("INVALID_STATUS", await Code(await AnswerQuote(quoteId, "Agree", residentShare: 100000)));

        // Work goes on; the same share at the assessment closes the record without asking again.
        await Data(await Progress(taskId, technician));
        await Data(await Complete(taskId, technician));
        var assessed = await Data(await Assess(requestId, "Shared", 100000));
        Assert.Equal(MaintenanceRequestStatus.Closed, Str(assessed, "status"));
        Assert.Equal(ResidentShareStatus.Pending, Str(assessed.GetProperty("assessment"), "shareStatus"));
    }

    [Fact]
    public async Task OwnerMayReviseTheSplitOnceAfterARefusalThenDecide()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Cư dân không đồng ý");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Resident"));

        Assert.Equal("TOO_EARLY", await Code(await ResolveQuote(quoteId, "Proceed")));
        Assert.Equal("INVALID_STATUS", await Code(await ResolveQuote(quoteId, "Revise", "Shared", 50000)));
        Assert.Equal("MSG02", await Code(await AnswerQuote(quoteId, "Disagree")));
        await Data(await AnswerQuote(quoteId, "Disagree", "Máy hỏng do cũ, không phải do tôi."));
        var row = (await Data(await _client.Get("/api/v1/maintenance/requests", _owner))).EnumerateArray().Single(r => Id(r) == requestId);
        Assert.Equal("ResidentDisagreed", Str(row, "costConsent"));
        Assert.Equal("RESIDENT_CONSENT_PENDING", await Code(await Progress(taskId, technician)));

        Assert.Equal("MSG03", await Code(await ResolveQuote(quoteId, "Revise", "Shared", 250000)));
        var revised = await Data(await ResolveQuote(quoteId, "Revise", "Shared", 50000));
        var quote = revised.GetProperty("quotes").EnumerateArray().Single(q => Id(q) == quoteId);
        Assert.Equal(ResidentConsent.Pending, Str(quote, "residentConsent"));
        Assert.Equal(1, quote.GetProperty("consentRevisions").GetInt32());

        await Data(await AnswerQuote(quoteId, "Disagree", "Vẫn không đồng ý."));
        Assert.Equal("REVISION_LIMIT", await Code(await ResolveQuote(quoteId, "Revise", "Shared", 20000)));
        var decided = await Data(await ResolveQuote(quoteId, "Proceed"));
        Assert.Equal(ResidentConsent.OwnerDecided,
            Str(decided.GetProperty("quotes").EnumerateArray().Single(q => Id(q) == quoteId), "residentConsent"));
        await Data(await Progress(taskId, technician));

        // Nothing was agreed, so any resident share at the assessment needs confirmation.
        await Data(await Complete(taskId, technician));
        var assessed = await Data(await Assess(requestId, "Shared", 50000));
        Assert.Equal(MaintenanceRequestStatus.Completed, Str(assessed, "status"));
        Assert.Equal(ResidentShareStatus.Awaiting, Str(assessed.GetProperty("assessment"), "shareStatus"));
    }

    [Fact]
    public async Task OwnerMayGoAheadAloneOnlyAfterThreeDaysWithoutAnswer()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Cư dân không phản hồi");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Resident"));

        Assert.Equal("TOO_EARLY", await Code(await ResolveQuote(quoteId, "Proceed")));
        await Age<MaintenanceQuote>(quoteId, nameof(MaintenanceQuote.ConsentRequestedAt));
        var decided = await Data(await ResolveQuote(quoteId, "Proceed"));
        var ownerDecided = decided.GetProperty("timeline").EnumerateArray().Last(e => Str(e, "action") == MaintenanceEventAction.OwnerDecided);
        Assert.Contains("chưa phản hồi", Str(ownerDecided, "note"));
        Assert.Equal("INVALID_STATUS", await Code(await AnswerQuote(quoteId, "Agree")));
        await Data(await Progress(taskId, technician));
    }

    [Fact]
    public async Task UrgentWorkMayStartFirstAndAnOwnerShareNeedsNoAgreement()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Sửa khẩn cấp");
        var quoteId = await Quote(taskId, technician, requestId);
        var approved = await Data(await Approve(quoteId, "Resident", proceedNow: true));
        Assert.Equal(ResidentConsent.OwnerDecided,
            Str(approved.GetProperty("quotes").EnumerateArray().Single(q => Id(q) == quoteId), "residentConsent"));
        await Data(await Progress(taskId, technician));

        var (otherId, otherTask, _, otherTechnician) = await AcceptedTask("Chủ nhà chịu");
        var otherQuote = await Quote(otherTask, otherTechnician, otherId);
        var ownerPays = await Data(await Approve(otherQuote, "Owner"));
        Assert.Equal(ResidentConsent.NotNeeded,
            Str(ownerPays.GetProperty("quotes").EnumerateArray().Single(q => Id(q) == otherQuote), "residentConsent"));
        Assert.Empty((await Data(await _client.Get($"/api/v1/maintenance/requests/{otherId}", _resident))).GetProperty("quotes").EnumerateArray());
        await Data(await Progress(otherTask, otherTechnician));
    }

    [Fact]
    public async Task OnlyTheResidentOfTheRequestAnswersAndAnEndedAssignmentCannotBeAgreed()
    {
        var (requestId, taskId, assignmentId, technician) = await AcceptedTask("Quyền trả lời");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Resident"));

        var resident2 = await factory.TokenAsync(_client, MaintenanceApiFactory.Resident2Email);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await AnswerQuote(quoteId, "Agree", token: resident2)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AnswerQuote(quoteId, "Agree", token: _owner)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AnswerQuote(quoteId, "Agree", token: technician)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ResolveQuote(quoteId, "Proceed", token: otherOwner)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ResolveQuote(quoteId, "Proceed", token: _resident)).StatusCode);

        // The assignment is cancelled: the old agreement request lapses; a new technician quotes and asks again.
        await Data(await _client.Post($"/api/v1/maintenance/assignments/{assignmentId}/cancel", new { reason = "Đổi thợ." }, _owner));
        Assert.Equal("INVALID_STATUS", await Code(await AnswerQuote(quoteId, "Agree")));
        Assert.Equal("INVALID_STATUS", await Code(await ResolveQuote(quoteId, "Proceed")));
    }

    // ------------------------------------------------------------------ after the repair
    [Fact]
    public async Task ACostAboveTheAgreedShareWaitsForTheResidentWhoMayDisputeIt()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Phát sinh chi phí");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Shared", 100000));
        await Data(await AnswerQuote(quoteId, "Agree"));
        await Data(await Complete(taskId, technician));

        var assessed = await Data(await Assess(requestId, "Shared", 150000));
        Assert.Equal(MaintenanceRequestStatus.Completed, Str(assessed, "status"));
        Assert.Equal(ResidentShareStatus.Awaiting, Str(assessed.GetProperty("assessment"), "shareStatus"));
        Assert.Equal("MSG04", await Code(await Assess(requestId, "Owner")));
        Assert.Equal("TOO_EARLY", await Code(await CloseUnagreed(requestId)));
        Assert.Equal(HttpStatusCode.Forbidden, (await AnswerAssessment(requestId, "Agree", token: _owner)).StatusCode);
        var resident2 = await factory.TokenAsync(_client, MaintenanceApiFactory.Resident2Email);
        Assert.Equal(HttpStatusCode.NotFound, (await AnswerAssessment(requestId, "Agree", token: resident2)).StatusCode);

        // The resident disputes; the owner re-assesses once (bearing the extra 50.000 đ) and it closes at the agreed share.
        Assert.Equal("MSG02", await Code(await AnswerAssessment(requestId, "Disagree")));
        await Data(await AnswerAssessment(requestId, "Disagree", "Thợ không báo phát sinh."));
        var revised = await Data(await Assess(requestId, "Shared", 100000));
        Assert.Equal(MaintenanceRequestStatus.Closed, Str(revised, "status"));
        Assert.Equal(ResidentShareStatus.Pending, Str(revised.GetProperty("assessment"), "shareStatus"));
        Assert.Equal(1, revised.GetProperty("assessment").GetProperty("revisions").GetInt32());
        Assert.Equal("INVALID_STATUS", await Code(await AnswerAssessment(requestId, "Agree")));
    }

    [Fact]
    public async Task OwnerClosesWithoutAgreementAfterADisputeOrNoAnswerAndNothingIsBilled()
    {
        // No quote at all: the resident is asked only after the repair.
        var (requestId, taskId, _, technician) = await AcceptedTask("Đóng khi không đồng ý");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Owner"));
        await Data(await Complete(taskId, technician));
        await Data(await Assess(requestId, "Resident"));
        await Data(await AnswerAssessment(requestId, "Disagree", "Không phải lỗi của tôi."));

        // A second dispute after the revision: the owner can only close.
        await Data(await Assess(requestId, "Shared", 120000));
        await Data(await AnswerAssessment(requestId, "Disagree", "Vẫn không đồng ý."));
        Assert.Equal("REVISION_LIMIT", await Code(await Assess(requestId, "Shared", 60000)));
        var closed = await Data(await CloseUnagreed(requestId));
        Assert.Equal(MaintenanceRequestStatus.Closed, Str(closed, "status"));
        Assert.Equal(ResidentShareStatus.Unagreed, Str(closed.GetProperty("assessment"), "shareStatus"));
        // The list marks it as not agreed, so the resident is not told they owe it.
        var listed = (await Data(await _client.Get("/api/v1/maintenance/requests", _resident))).EnumerateArray().Single(r => Id(r) == requestId);
        Assert.Equal("Unagreed", Str(listed, "costConsent"));
        // Not billed automatically, but the owner can still record it collected or waived.
        var waived = await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/resident-share",
            new { outcome = "Waived", note = "Thoả thuận lại." }, _owner));
        Assert.Equal(ResidentShareStatus.Waived, Str(waived.GetProperty("assessment"), "shareStatus"));

        // Silence for a day also lets the owner close.
        var (silentId, silentTask, _, silentTechnician) = await AcceptedTask("Cư dân im lặng");
        var silentQuote = await Quote(silentTask, silentTechnician, silentId);
        await Data(await Approve(silentQuote, "Owner"));
        await Data(await Complete(silentTask, silentTechnician));
        await Data(await Assess(silentId, "Resident"));
        Assert.Equal("TOO_EARLY", await Code(await CloseUnagreed(silentId)));
        await Age<MaintenanceAssessment>(await AssessmentId(silentId), nameof(MaintenanceAssessment.AssessedAt));
        var silentClosed = await Data(await CloseUnagreed(silentId));
        Assert.Equal(ResidentShareStatus.Unagreed, Str(silentClosed.GetProperty("assessment"), "shareStatus"));
        Assert.Equal("INVALID_STATUS", await Code(await CloseUnagreed(silentId)));
    }

    // ------------------------------------------------------------------ edge cases
    [Fact]
    public async Task ANewerApprovedQuoteReplacesTheOneWaitingForTheResident()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Báo giá mới thay báo giá cũ");
        var first = await Quote(taskId, technician, requestId);
        await Data(await Approve(first, "Resident"));

        // The technician sends a new price; the owner approves it and pays it all.
        var second = await Quote(taskId, technician, requestId);
        await Data(await Approve(second, "Owner"));

        Assert.Equal("INVALID_STATUS", await Code(await AnswerQuote(first, "Agree")));
        // The resident no longer sees the replaced quote (the new one costs them nothing).
        Assert.Empty((await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _resident))).GetProperty("quotes").EnumerateArray());
        Assert.Equal("INVALID_STATUS", await Code(await ResolveQuote(first, "Proceed")));
        var row = (await Data(await _client.Get("/api/v1/maintenance/requests", _owner))).EnumerateArray().Single(r => Id(r) == requestId);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("costConsent").ValueKind);
        var mine = (await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician))).EnumerateArray().Single(x => Id(x) == taskId);
        Assert.False(mine.GetProperty("awaitingResident").GetBoolean());
        await Data(await Progress(taskId, technician));
    }

    [Fact]
    public async Task ATechnicianWhoCannotStartMayStillReportThatTheRepairFailed()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Không sửa được");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Resident"));

        Assert.Equal("RESIDENT_CONSENT_PENDING", await Code(await Complete(taskId, technician)));
        var failed = await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician,
            new Dictionary<string, string?>
            {
                ["outcome"] = "Failed", ["failureCode"] = "Other", ["result"] = "Đã kiểm tra.", ["failureReason"] = "Cần thay cả dàn nóng, vượt khả năng.",
            }, 1));
        Assert.Equal(TaskProgress.Failed, Str(failed, "progress"));
        Assert.Equal(MaintenanceRequestStatus.Pending, Str(failed, "requestStatus"));
        // The agreement request lapsed with the assignment.
        Assert.Equal("INVALID_STATUS", await Code(await AnswerQuote(quoteId, "Agree")));
    }

    [Fact]
    public async Task AnAgreementDoesNotCoverARepairThatFailed()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Đã đồng ý nhưng sửa thất bại");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Shared", 100000));
        await Data(await AnswerQuote(quoteId, "Agree"));
        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician,
            new Dictionary<string, string?> { ["outcome"] = "Failed", ["failureCode"] = "Other", ["result"] = "Đã kiểm tra.", ["failureReason"] = "Hỏng bo mạch." }, 1));

        // The failed visit is not assessed; the request waits for another technician and nothing is billed.
        Assert.Equal("INVALID_STATUS", await Code(await Assess(requestId, "Shared", 100000)));
        var detail = await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _owner));
        Assert.Equal(MaintenanceRequestStatus.Pending, Str(detail, "status"));
        Assert.Equal(JsonValueKind.Null, detail.GetProperty("assessment").ValueKind);
    }

    private async Task<List<string>> NotificationTitles(string token, Guid requestId) =>
        (await Data(await _client.Get("/api/v1/notifications", token))).EnumerateArray()
            .Where(n => n.GetProperty("referenceId").ValueKind == JsonValueKind.String && n.GetProperty("referenceId").GetGuid() == requestId)
            .Select(n => Str(n, "title"))
            .ToList();

    [Fact]
    public async Task OwnerSetsTheRepairDateOnceTheCostIsAgreed()
    {
        var (requestId, taskId, assignmentId, technician) = await AcceptedTask("Hẹn ngày sửa sau báo giá");
        await Age<MaintenanceAssignment>(assignmentId, nameof(MaintenanceAssignment.ScheduledAt));
        async Task<(string Purpose, bool Needs)> Task_() => (await Data(await _client.Get($"/api/v1/maintenance/tasks/{taskId}", technician))) is var d
            ? (Str(d, "visitPurpose"), d.GetProperty("needsRepairDate").GetBoolean()) : default;
        async Task<bool> Listed(string token) => (await Data(await _client.Get("/api/v1/maintenance/requests", token))).EnumerateArray()
            .Single(r => Id(r) == requestId).GetProperty("needsRepairDate").GetBoolean();

        // The inspection and the resident's answer come first.
        Assert.Equal(("Inspection", false), await Task_());
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Resident"));
        Assert.Equal(("Inspection", false), await Task_());
        Assert.False(await Listed(_owner));

        await Data(await AnswerQuote(quoteId, "Agree"));
        Assert.Equal(("Inspection", true), await Task_());
        Assert.True(await Listed(_owner));
        Assert.True(await Listed(_resident));
        var mine = (await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician))).EnumerateArray().Single();
        Assert.True(mine.GetProperty("needsRepairDate").GetBoolean());

        // 09:00 in Viet Nam, three days from now.
        var at = DateTime.UtcNow.Date.AddDays(3).AddHours(2);
        var moved = await Data(await _client.Post($"/api/v1/maintenance/assignments/{assignmentId}/reschedule", new { scheduledAt = at }, _owner));
        Assert.Equal("Repair", Str(moved.GetProperty("currentAssignment"), "visitPurpose"));
        Assert.Equal(("Repair", false), await Task_());
        Assert.False(await Listed(_owner));
        Assert.Contains("Đã hẹn ngày sửa", await NotificationTitles(technician, requestId));
        Assert.Contains("Đã hẹn ngày sửa", await NotificationTitles(_resident, requestId));
        // The date does not block an earlier repair.
        await Data(await Progress(taskId, technician));
    }

    [Fact]
    public async Task AnAppointmentAheadOrUrgentWorkNeedsNoNewRepairDate()
    {
        async Task<bool> Needs(Guid requestId) => (await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _owner)))
            .GetProperty("currentAssignment").GetProperty("needsRepairDate").GetBoolean();

        var ahead = await AcceptedTask("Lịch hẹn còn ở phía trước");
        await Data(await _client.Post($"/api/v1/maintenance/assignments/{ahead.AssignmentId}/reschedule",
            new { scheduledAt = DateTime.UtcNow.Date.AddDays(3).AddHours(2) }, _owner));
        Assert.Contains("Đã đặt giờ hẹn kiểm tra", await NotificationTitles(ahead.Technician, ahead.RequestId));
        await Data(await Approve(await Quote(ahead.TaskId, ahead.Technician, ahead.RequestId), "Owner"));
        Assert.False(await Needs(ahead.RequestId));

        var unset = await AcceptedTask("Chưa đặt lịch");
        await Data(await Approve(await Quote(unset.TaskId, unset.Technician, unset.RequestId), "Owner"));
        Assert.True(await Needs(unset.RequestId));
        // It can be repaired on the spot, which answers the question.
        await Data(await Progress(unset.TaskId, unset.Technician));
        Assert.False(await Needs(unset.RequestId));
    }

    [Fact]
    public async Task PhoneNumbersGoToThePeopleWhoArrangeTheVisit()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Số điện thoại liên hệ");
        var owner = await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _owner));
        var resident = await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _resident));
        var task = await Data(await _client.Get($"/api/v1/maintenance/tasks/{taskId}", technician));

        Assert.Equal(JsonValueKind.Null, owner.GetProperty("owner").ValueKind);
        Assert.Equal(task.GetProperty("residentPhone").GetString(), owner.GetProperty("resident").GetProperty("phone").GetString());
        Assert.Equal(JsonValueKind.Null, resident.GetProperty("resident").GetProperty("phone").ValueKind);
        Assert.Equal(Str(task, "ownerName"), Str(resident.GetProperty("owner"), "fullName"));
        Assert.Equal(task.GetProperty("ownerPhone").GetString(), resident.GetProperty("owner").GetProperty("phone").GetString());
    }

    [Fact]
    public async Task TakingTheWholeCostAfterARefusalTellsTheOtherSide()
    {
        var (requestId, taskId, _, technician) = await AcceptedTask("Chủ nhà nhận chịu");
        var quoteId = await Quote(taskId, technician, requestId);
        await Data(await Approve(quoteId, "Resident"));
        await Data(await AnswerQuote(quoteId, "Disagree", "Không phải lỗi của tôi."));

        // Before the repair: the technician learns they can start.
        await Data(await ResolveQuote(quoteId, "Revise", "Owner"));
        Assert.Contains("Có thể bắt đầu sửa", await NotificationTitles(technician, requestId));
        await Data(await Progress(taskId, technician));

        // After the repair: a disputed cost re-assessed as the owner's tells the resident the record is closed.
        await Data(await Complete(taskId, technician));
        await Data(await Assess(requestId, "Resident"));
        await Data(await AnswerAssessment(requestId, "Disagree", "Không đồng ý."));
        var closed = await Data(await Assess(requestId, "Owner"));
        Assert.Equal(MaintenanceRequestStatus.Closed, Str(closed, "status"));
        Assert.Contains("Chủ nhà chịu toàn bộ chi phí sửa chữa", await NotificationTitles(_resident, requestId));
    }
}
