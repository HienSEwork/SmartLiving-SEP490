using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Push;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Maintenance;

/// <summary>End-to-end tests of FE-10 … FE-14 (API-053 … API-077) through the HTTP API.</summary>
public sealed class MaintenanceWorkflowTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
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
    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Data(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await Body(response);
        Assert.True(expected == response.StatusCode, $"Expected {expected} but got {response.StatusCode}: {body}");
        return body.GetProperty("data");
    }

    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    private static Guid Id(JsonElement element, string property = "id") => element.GetProperty(property).GetGuid();

    private static string Str(JsonElement element, string property) => element.GetProperty(property).GetString()!;

    private Task<HttpResponseMessage> PostRequest(string? token = null, string title = "Máy lạnh không mát",
        string? priority = "High", int images = 1, Guid? roomId = null, string category = "AirConditioner") =>
        _client.PostForm("/api/v1/maintenance/requests", token ?? _resident, new Dictionary<string, string?>
        {
            ["roomId"] = roomId?.ToString(),
            ["category"] = category,
            ["title"] = title,
            ["description"] = "Máy lạnh chạy nhưng không ra hơi lạnh.",
            ["priority"] = priority,
        }, images);

    private async Task<JsonElement> CreateRequest(string title = "Máy lạnh không mát", string? priority = "High") =>
        await Data(await PostRequest(title: title, priority: priority), HttpStatusCode.Created);

    /// <summary>UC-48 multipart PUT; <paramref name="removeAttachmentIds"/> are sent as repeated form fields.</summary>
    private async Task<HttpResponseMessage> EditRequest(Guid id, string title, string priority = "Medium",
        IEnumerable<Guid>? removeAttachmentIds = null, int images = 0, string? token = null)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Plumbing"), "category" },
            { new StringContent(title), "title" },
            { new StringContent("Nước chảy liên tục."), "description" },
            { new StringContent(priority), "priority" },
        };
        foreach (var attachmentId in removeAttachmentIds ?? [])
        {
            form.Add(new StringContent(attachmentId.ToString()), "removeAttachmentIds");
        }
        for (var i = 0; i < images; i++)
        {
            var file = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, (byte)i]);
            file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
            form.Add(file, "images", "photo.jpg");
        }
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/maintenance/requests/{id}") { Content = form };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token ?? _resident);
        return await _client.SendAsync(request);
    }

    private static List<Guid> ReportImageIds(JsonElement detail) =>
        detail.GetProperty("attachments").EnumerateArray().Select(a => Id(a)).ToList();

    private static string NewPhone() => "09" + Random.Shared.Next(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture);

    /// <summary>Adds a technician to the demo owner's roster and puts a login on it through an accepted invitation.</summary>
    private async Task<(Guid Id, string Token)> AddTechnician(string specialty = "Electrical")
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var token = await factory.TokenAsync(_client, email);
        // FE-14: the owner invites the account by email and the technician accepts after signing in.
        await Data(await _client.Post("/api/v1/technicians", new { email }, _owner), HttpStatusCode.Created);
        var invitation = (await Data(await _client.Get("/api/v1/technician-invitations/mine", token))).EnumerateArray().First();
        var joined = await Data(await _client.Post($"/api/v1/technician-invitations/{invitation.GetProperty("id").GetGuid()}/accept",
            new { phone = NewPhone(), specialty }, token));
        return (Id(joined, "technicianId"), token);
    }

    /// <summary>A roster entry without a login (added before invitations worked by email only).</summary>
    private async Task<Guid> AddEntryWithoutLogin(string ownerEmail = MaintenanceApiFactory.OwnerEmail)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var owner = await db.Users.SingleAsync(u => u.Email == ownerEmail);
        var technician = new Technician(Guid.NewGuid(), owner.Id, null, "Thợ chưa có tài khoản", NewPhone(), "General", DateTime.UtcNow);
        db.Technicians.Add(technician);
        await db.SaveChangesAsync();
        return technician.Id;
    }

    private async Task<JsonElement> Assign(Guid requestId, Guid technicianId) =>
        await Data(await _client.Post($"/api/v1/maintenance/requests/{requestId}/assign",
            new { technicianId, scheduledAt = DateTime.UtcNow.Date.AddDays(1).AddHours(2), note = "Kiểm tra gas." }, _owner));

    private async Task<JsonElement> AssignWithQuote(Guid requestId, Guid technicianId, bool quoteRequired = true, decimal? costLimit = 400000) =>
        await Data(await _client.Post($"/api/v1/maintenance/requests/{requestId}/assign",
            new { technicianId, quoteRequired, costLimit }, _owner));

    private Task<HttpResponseMessage> SubmitQuote(Guid taskId, string token, decimal? materialCost = 150000, decimal? laborCost = 100000,
        string? note = "Thay ổ cắm và dây điện.") =>
        _client.Post($"/api/v1/maintenance/tasks/{taskId}/quote", new { materialCost, laborCost, note }, token);

    private Task<HttpResponseMessage> Decide(Guid quoteId, string decision, string? note = null) =>
        _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision", new { decision, note }, _owner);

    private async Task<Guid> OwnerQuoteId(Guid requestId, int index = 0) =>
        Id((await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _owner))).GetProperty("quotes")[index]);

    private static Guid TaskId(JsonElement detail) => Id(detail.GetProperty("currentAssignment"), "taskId");

    private static Guid AssignmentId(JsonElement detail) => Id(detail.GetProperty("currentAssignment"));

    private Task<HttpResponseMessage> Complete(Guid taskId, string token, string outcome = "Success", string? failureReason = null,
        string? failureCode = null, string? result = "Đã nạp gas, máy lạnh hoạt động bình thường.") =>
        _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", token, new Dictionary<string, string?>
        {
            ["outcome"] = outcome,
            ["result"] = result,
            ["failureCode"] = failureCode,
            ["failureReason"] = failureReason,
        }, images: 1);

    // ------------------------------------------------------------------ full workflow
    [Fact]
    public async Task RequestAssignAcceptProgressCompleteAndAssessProducesAFullTimeline()
    {
        // API-053 create (Pending, with image)
        var created = await CreateRequest();
        var requestId = Id(created);
        Assert.Equal(MaintenanceRequestStatus.Pending, Str(created, "status"));
        Assert.Matches(@"^YC-\d{4}-\d{4}$", Str(created, "requestNo"));
        Assert.Equal("A101", Str(created.GetProperty("location"), "roomCode"));
        Assert.Single(created.GetProperty("attachments").EnumerateArray());
        Assert.True(created.GetProperty("canEdit").GetBoolean());

        // API-054 resident and owner both see it
        var mine = await Data(await _client.Get("/api/v1/maintenance/requests", _resident));
        Assert.Contains(mine.EnumerateArray(), r => Id(r) == requestId);
        var owned = await Data(await _client.Get("/api/v1/maintenance/requests?status=pending", _owner));
        Assert.Contains(owned.EnumerateArray(), r => Id(r) == requestId);

        // API-058 board, API-059 picker, API-060 assign
        var board = await Data(await _client.Get("/api/v1/maintenance/board?sortBy=priority", _owner));
        Assert.Contains(board.EnumerateArray(), r => Id(r) == requestId);
        var (technicianId, technician) = await AddTechnician();
        var available = await Data(await _client.Get("/api/v1/technicians/available?specialty=electrical", _owner));
        Assert.Contains(available.EnumerateArray(), t => Id(t) == technicianId);

        var assigned = await Assign(requestId, technicianId);
        Assert.Equal(MaintenanceRequestStatus.Assigned, Str(assigned, "status"));
        Assert.Equal(TaskProgress.Assigned, Str(assigned.GetProperty("currentAssignment"), "taskProgress"));
        var taskId = TaskId(assigned);
        board = await Data(await _client.Get("/api/v1/maintenance/board", _owner));
        Assert.DoesNotContain(board.EnumerateArray(), r => Id(r) == requestId);

        // API-063 / API-064 technician sees the task with location and images
        var tasks = await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician));
        Assert.Contains(tasks.EnumerateArray(), t => Id(t) == taskId);
        var task = await Data(await _client.Get($"/api/v1/maintenance/tasks/{taskId}", technician));
        Assert.Equal("45 Duong 3/2", Str(task.GetProperty("location"), "address"));
        Assert.Single(task.GetProperty("attachments").EnumerateArray());

        // API-065 accept, API-066 progress (Accepted -> InProgress), API-067 complete
        task = await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        Assert.Equal(TaskProgress.Accepted, Str(task, "progress"));
        Assert.Equal(MaintenanceRequestStatus.Accepted, Str(task, "requestStatus"));

        task = await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Đã kiểm tra, cần nạp gas." }, images: 2));
        Assert.Equal(TaskProgress.InProgress, Str(task, "progress"));
        Assert.Equal(MaintenanceRequestStatus.InProgress, Str(task, "requestStatus"));
        var progressNote = task.GetProperty("progressNotes").EnumerateArray().Single(n => Str(n, "action") == MaintenanceEventAction.Progress);
        Assert.Equal(2, progressNote.GetProperty("attachments").GetArrayLength());

        task = await Data(await Complete(taskId, technician));
        Assert.Equal(TaskProgress.Completed, Str(task, "progress"));
        Assert.Equal(MaintenanceRequestStatus.Completed, Str(task, "requestStatus"));

        // API-068 / API-069 owner history with the full timeline and actors
        var history = await Data(await _client.Get($"/api/v1/maintenance/history?technicianId={technicianId}&status=Completed", _owner));
        var item = Assert.Single(history.EnumerateArray());
        Assert.Equal(requestId, Id(item));
        Assert.Equal(TaskProgress.Completed, Str(item, "taskProgress"));
        var record = await Data(await _client.Get($"/api/v1/maintenance/history/{requestId}", _owner));
        var actions = record.GetProperty("timeline").EnumerateArray().Select(e => Str(e, "action")).ToList();
        Assert.Equal([MaintenanceEventAction.Created, MaintenanceEventAction.Assigned, MaintenanceEventAction.Accepted,
            MaintenanceEventAction.Progress, MaintenanceEventAction.Completed], actions);
        Assert.All(record.GetProperty("timeline").EnumerateArray(), e => Assert.False(string.IsNullOrEmpty(Str(e, "actorName"))));

        // API-072 assessment: no quote here, so the owner enters materials and labour. The resident never agreed to pay
        // before the repair (BR-38), so the record waits for the resident's confirmation before it closes; only once.
        var assessed = await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/assessment",
            new { costParty = "shared", materialCost = 300000, laborCost = 200000, residentShare = 100000, note = "Cư dân dùng sai cách." }, _owner));
        Assert.Equal(MaintenanceRequestStatus.Completed, Str(assessed, "status"));
        Assert.Equal(ResidentShareStatus.Awaiting, Str(assessed.GetProperty("assessment"), "shareStatus"));
        var confirmed = await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/assessment/resident-response",
            new { decision = "Agree", residentShare = 100000 }, _resident));
        Assert.Equal(MaintenanceRequestStatus.Closed, Str(confirmed, "status"));
        Assert.Equal(ResidentShareStatus.Pending, Str(confirmed.GetProperty("assessment"), "shareStatus"));
        Assert.Equal(300000m, assessed.GetProperty("assessment").GetProperty("materialCost").GetDecimal());
        Assert.Equal(200000m, assessed.GetProperty("assessment").GetProperty("laborCost").GetDecimal());
        Assert.Equal(500000m, assessed.GetProperty("assessment").GetProperty("totalCost").GetDecimal());
        Assert.Equal(100000m, assessed.GetProperty("assessment").GetProperty("residentShare").GetDecimal());
        var again = await _client.Post($"/api/v1/maintenance/history/{requestId}/assessment", new { costParty = "Owner" }, _owner);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        // API-071 my history for resident and technician; API-070 room history
        var residentHistory = await Data(await _client.Get("/api/v1/maintenance/history/mine", _resident));
        Assert.Contains(residentHistory.EnumerateArray(), r => Id(r) == requestId);
        var technicianHistory = await Data(await _client.Get("/api/v1/maintenance/history/mine", technician));
        Assert.Contains(technicianHistory.EnumerateArray(), r => Id(r) == requestId);
        var roomHistory = await Data(await _client.Get($"/api/v1/rooms/{MaintenanceApiFactory.RoomA101}/maintenance-history?category=airconditioner", _owner));
        Assert.Contains(roomHistory.EnumerateArray(), r => Id(r) == requestId && Str(r, "result").Length > 0);
    }

    // ------------------------------------------------------------------ FE-10 request rules
    [Fact]
    public async Task ResidentCanOnlyReportForTheRoomTheyOccupy()
    {
        var response = await PostRequest(roomId: MaintenanceApiFactory.RoomA102);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("ROOM_NOT_OCCUPIED", await Code(response));
    }

    [Fact]
    public async Task OwnerCannotCreateRequests()
    {
        var response = await PostRequest(token: _owner);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateValidatesRequiredFieldsPriorityAndImages()
    {
        Assert.Equal("MSG02", await Code(await PostRequest(title: " ")));
        Assert.Equal("MSG03", await Code(await PostRequest(priority: "Critical")));
        Assert.Equal("MSG03", await Code(await PostRequest(images: 6)));
        var pdf = await _client.PostForm("/api/v1/maintenance/requests", _resident, new Dictionary<string, string?>
        {
            ["category"] = "Plumbing", ["title"] = "Rò rỉ", ["description"] = "Rò rỉ nước.",
        }, images: 1, contentType: "application/pdf", fileName: "doc.pdf", content: "%PDF-1.4 sample document"u8.ToArray());
        Assert.Equal("MSG03", await Code(pdf));
    }

    [Fact]
    public async Task OnlyHighAndUrgentRequestsAreAlertedOnZalo()
    {
        List<string> About(JsonElement request) =>
            factory.Zalo.Sent.Where(m => m.Contains(Str(request, "requestNo") + '\n', StringComparison.Ordinal)).ToList();

        var urgent = await CreateRequest("Chập điện ổ cắm", "Urgent");
        var low = await CreateRequest("Bản lề tủ lỏng", "Medium");

        var alert = Assert.Single(About(urgent));
        Assert.Contains("KHẨN CẤP", alert, StringComparison.Ordinal);
        Assert.Contains("A101", alert, StringComparison.Ordinal);
        Assert.DoesNotContain("Máy lạnh chạy nhưng", alert, StringComparison.Ordinal);   // only the title, not the description
        Assert.Empty(About(low));

        // Raised from normal to Urgent: alerted once; saving again at the same level does not repeat it.
        await Data(await EditRequest(Id(low), "Bản lề tủ rơi", "Urgent"));
        await Data(await EditRequest(Id(low), "Bản lề tủ rơi hẳn", "Urgent"));
        Assert.Single(About(low));
    }

    [Fact]
    public async Task RequestCanBeEditedAndCancelledOnlyWhilePending()
    {
        var created = await CreateRequest("Vòi nước rò rỉ", "High");
        var id = Id(created);

        var updated = await Data(await EditRequest(id, "Vòi nước rò rỉ mạnh"));
        Assert.Equal("Vòi nước rò rỉ mạnh", Str(updated, "title"));
        Assert.Equal("Medium", Str(updated, "priority"));

        var (technicianId, _) = await AddTechnician("Plumbing");
        await Assign(id, technicianId);

        var locked = await EditRequest(id, "Đổi nội dung", "Medium", images: 1);
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("REQUEST_LOCKED", await Code(locked));
        var cancel = await _client.Post($"/api/v1/maintenance/requests/{id}/cancel", new { reason = "Tự sửa được." }, _resident);
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Equal("INVALID_STATUS", await Code(cancel));
    }

    [Fact]
    public async Task CancelledRequestLeavesTheAssignmentQueue()
    {
        var id = Id(await CreateRequest("Bóng đèn hư", "Urgent"));

        var cancelled = await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/cancel", new { reason = "Đã tự thay." }, _resident));

        Assert.Equal(MaintenanceRequestStatus.Cancelled, Str(cancelled, "status"));
        Assert.False(cancelled.GetProperty("canCancel").GetBoolean());
        var board = await Data(await _client.Get("/api/v1/maintenance/board", _owner));
        Assert.DoesNotContain(board.EnumerateArray(), r => Id(r) == id);
        var (technicianId, _) = await AddTechnician();
        var assign = await _client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId }, _owner);
        Assert.Equal(HttpStatusCode.Conflict, assign.StatusCode);
    }

    private static readonly Dictionary<string, string?> ReportFields = new()
    {
        ["category"] = "Electrical", ["title"] = "Ổ cắm hỏng", ["description"] = "Ổ cắm chập điện.",
    };

    [Fact]
    public async Task FilesThatAreNotImagesAreRejectedEvenWhenRenamedToAnImageName()
    {
        // Each of these claims to be an image (name and content type) but the bytes say otherwise.
        (string Name, string Type, byte[] Content)[] fakes =
        [
            ("photo.jpg", "image/jpeg", "This is a plain text document, not a picture."u8.ToArray()),
            ("photo.png", "image/png", "%PDF-1.4 renamed document"u8.ToArray()),
            ("photo.webp", "image/webp", "<html><script>alert(1)</script></html>"u8.ToArray()),
            ("photo.jpg", "image/jpeg", [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00, 0x00, 0x00]),   // Windows executable ("MZ")
            ("photo.jpg", "image/jpeg", [0xFF, 0xD8]),                                                              // too short to be a JPEG
        ];
        var before = (await Data(await _client.Get("/api/v1/maintenance/requests", _resident))).GetArrayLength();

        foreach (var (name, type, content) in fakes)
        {
            var response = await _client.PostForm("/api/v1/maintenance/requests", _resident, ReportFields, 1, type, name, content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await Body(response);
            Assert.Equal("MSG03", body.GetProperty("code").GetString());
            Assert.Equal("images", body.GetProperty("field").GetString());
        }

        // Nothing was created.
        Assert.Equal(before, (await Data(await _client.Get("/api/v1/maintenance/requests", _resident))).GetArrayLength());
    }

    [Fact]
    public async Task ImagesAreRecognisedByContentAndStoredWithTheirRealType()
    {
        var png = SampleFiles.Png;
        var webp = "RIFFabcdWEBPVP8 "u8.ToArray();

        // A real PNG named photo.jpg is an image; it is stored and served as PNG, not as the JPEG the client claimed.
        var asPng = await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, ReportFields, 1, "image/jpeg", "photo.jpg", png),
            HttpStatusCode.Created);
        var pngResponse = await _client.Get(
            $"/api/v1/maintenance/requests/{Id(asPng)}/attachments/{ReportImageIds(asPng)[0]}", _resident);
        Assert.Equal(HttpStatusCode.OK, pngResponse.StatusCode);
        Assert.Equal("image/png", pngResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(pngResponse.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(png, await pngResponse.Content.ReadAsByteArrayAsync());

        // A WebP is accepted whatever the name says.
        var asWebp = await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, ReportFields, 1, "application/octet-stream", "scan.bin", webp),
            HttpStatusCode.Created);
        var webpResponse = await _client.Get(
            $"/api/v1/maintenance/requests/{Id(asWebp)}/attachments/{ReportImageIds(asWebp)[0]}", _resident);
        Assert.Equal("image/webp", webpResponse.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ProgressAndCompletionPhotosAreCheckedByContentToo()
    {
        var id = Id(await CreateRequest("Ảnh giả khi sửa"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        var fake = "not an image at all"u8.ToArray();

        var progress = await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Đã kiểm tra." }, 1, "image/jpeg", "during.jpg", fake);
        var complete = await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician,
            new Dictionary<string, string?> { ["outcome"] = "Success", ["result"] = "Đã sửa xong." }, 1, "image/png", "after.png", fake);

        Assert.Equal("MSG03", await Code(progress));
        Assert.Equal("MSG03", await Code(complete));
        // The task is untouched: it can still be completed with a genuine photo.
        Assert.Equal(TaskProgress.Completed, Str(await Data(await Complete(taskId, technician)), "progress"));
    }

    [Fact]
    public async Task CancellingARequestIsWrittenToTheAuditLog()
    {
        var created = await CreateRequest("Ổ cắm chập", "Medium");
        var id = Id(created);

        await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/cancel", new { reason = "Đã tự xử lý." }, _resident));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entry = Assert.Single(await db.AuditLogs.Where(a => a.EntityId == id.ToString()).ToListAsync());
        Assert.Equal("MAINTENANCE_REQUEST_CANCELLED", entry.Action);
        Assert.Equal(nameof(MaintenanceRequest), entry.EntityName);
        Assert.Equal(DatabaseInitializer.DemoIds.Resident, entry.ActorUserId);
        Assert.Contains(Str(created, "requestNo"), entry.Detail ?? string.Empty);
    }

    [Fact]
    public async Task EditReplacesReportImagesAndKeepsAtMostFive()
    {
        var created = await CreateRequest("Bồn rửa tắc", "Medium");
        var id = Id(created);
        var original = Assert.Single(ReportImageIds(created));

        // Remove the original photo and add two new ones.
        var updated = await Data(await EditRequest(id, "Bồn rửa tắc nghẽn", removeAttachmentIds: [original], images: 2));
        var kept = ReportImageIds(updated);
        Assert.Equal(2, kept.Count);
        Assert.DoesNotContain(original, kept);
        var edit = updated.GetProperty("timeline").EnumerateArray().Last();
        Assert.Equal(MaintenanceEventAction.Updated, Str(edit, "action"));
        Assert.Equal("Thêm 2 ảnh, xoá 1 ảnh.", Str(edit, "note"));

        // 2 kept + 4 new is more than 5.
        var tooMany = await EditRequest(id, "Bồn rửa tắc nghẽn", images: 4);
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Equal("MSG03", await Code(tooMany));

        // Only report photos of this request can be removed.
        var otherRequest = ReportImageIds(await CreateRequest("Yêu cầu khác"))[0];
        var foreign = await EditRequest(id, "Bồn rửa tắc nghẽn", removeAttachmentIds: [otherRequest]);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        var unchanged = await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", _resident));
        Assert.Equal(kept.Order(), ReportImageIds(unchanged).Order());
    }

    [Fact]
    public async Task ResidentSeesOnlyTheRoomsTheyOccupy()
    {
        var rooms = await Data(await _client.Get("/api/v1/maintenance/requests/rooms", _resident));

        var room = Assert.Single(rooms.EnumerateArray());
        Assert.Equal(MaintenanceApiFactory.RoomA101, Id(room, "roomId"));
        Assert.Equal("A101", Str(room, "roomCode"));
        Assert.Equal("Riverside", Str(room, "miniHouseName"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get("/api/v1/maintenance/requests/rooms", _owner)).StatusCode);
    }

    [Fact]
    public async Task RequestImagesAreStreamedOnlyToViewersOfTheRequest()
    {
        var created = await CreateRequest();
        var path = $"/api/v1/maintenance/requests/{Id(created)}/attachments/{ReportImageIds(created)[0]}";

        foreach (var viewer in new[] { _resident, _owner })
        {
            var response = await _client.Get(path, viewer);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x00], await response.Content.ReadAsByteArrayAsync());
        }
        var resident2 = await factory.TokenAsync(_client, MaintenanceApiFactory.Resident2Email);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get(path, resident2)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get(path, otherOwner)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.Get($"/api/v1/maintenance/requests/{Id(created)}/attachments/{Guid.NewGuid()}", _resident)).StatusCode);
    }

    [Fact]
    public async Task RequestsAreHiddenOutsideTheirDataScope()
    {
        var id = Id(await CreateRequest());
        var resident2 = await factory.TokenAsync(_client, MaintenanceApiFactory.Resident2Email);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/maintenance/requests/{id}", resident2)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/maintenance/requests/{id}", otherOwner)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/maintenance/history/{id}", otherOwner)).StatusCode);
        var otherBoard = await Data(await _client.Get("/api/v1/maintenance/board", otherOwner));
        Assert.DoesNotContain(otherBoard.EnumerateArray(), r => Id(r) == id);
        var list = await Data(await _client.Get("/api/v1/maintenance/requests", resident2));
        Assert.DoesNotContain(list.EnumerateArray(), r => Id(r) == id);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.Get($"/api/v1/rooms/{MaintenanceApiFactory.RoomA101}/maintenance-history", otherOwner)).StatusCode);
    }

    [Fact]
    public async Task BoardSortsByPriorityThenAge()
    {
        var low = Id(await CreateRequest("Board low", "Medium"));
        var urgent = Id(await CreateRequest("Board urgent", "Urgent"));

        var board = (await Data(await _client.Get("/api/v1/maintenance/board", _owner))).EnumerateArray().Select(r => Id(r)).ToList();
        Assert.True(board.IndexOf(urgent) < board.IndexOf(low));
        var byAge = (await Data(await _client.Get("/api/v1/maintenance/board?sortBy=createdAt&sortDirection=desc", _owner)))
            .EnumerateArray().Select(r => Id(r)).ToList();
        Assert.True(byAge.IndexOf(urgent) < byAge.IndexOf(low));
    }

    // ------------------------------------------------------------------ FE-11 assignment rules
    [Fact]
    public async Task OnlyActiveAvailableTechniciansOfTheOwnerCanBeAssigned()
    {
        var id = Id(await CreateRequest());
        var (busyId, busyToken) = await AddTechnician();
        await Data(await _client.Put("/api/v1/technicians/me/availability", new { availability = "Busy" }, busyToken));

        var busy = await _client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId = busyId }, _owner);
        Assert.Equal("TECHNICIAN_UNAVAILABLE", await Code(busy));
        var picker = await Data(await _client.Get("/api/v1/technicians/available", _owner));
        Assert.DoesNotContain(picker.EnumerateArray(), t => Id(t) == busyId);

        var foreign = await AddEntryWithoutLogin(MaintenanceApiFactory.OtherOwnerEmail);
        var notMine = await _client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId = foreign }, _owner);
        Assert.Equal(HttpStatusCode.NotFound, notMine.StatusCode);

        var noLogin = await _client.Post($"/api/v1/maintenance/requests/{id}/assign",
            new { technicianId = await AddEntryWithoutLogin() }, _owner);
        Assert.Equal("TECHNICIAN_NO_ACCOUNT", await Code(noLogin));
    }

    [Fact]
    public async Task ATechnicianWhoseAccountIsLockedIsNotOfferedOrAssigned()
    {
        var id = Id(await CreateRequest());
        var (lockedId, _) = await AddTechnician();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var userId = (await db.Technicians.SingleAsync(t => t.Id == lockedId)).UserId;
            (await db.Users.SingleAsync(u => u.Id == userId)).Lock("Vi phạm nội quy", DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        // BR-33: an administrator-locked login cannot receive or accept work.
        var picker = await Data(await _client.Get("/api/v1/technicians/available", _owner));
        Assert.DoesNotContain(picker.EnumerateArray(), t => Id(t) == lockedId);
        var refused = await _client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId = lockedId }, _owner);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("TECHNICIAN_ACCOUNT_LOCKED", await Code(refused));
    }

    [Fact]
    public async Task ReassignClosesThePreviousAssignmentAndTheOldTechnicianLosesTheTask()
    {
        var id = Id(await CreateRequest());
        var (firstId, first) = await AddTechnician();
        var (secondId, second) = await AddTechnician();
        var assigned = await Assign(id, firstId);
        var oldTask = TaskId(assigned);
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{oldTask}/accept", new { durationMinutes = 120 }, first));

        var same = await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/reassign", new { technicianId = firstId }, _owner);
        Assert.Equal("MSG03", await Code(same));
        var reassigned = await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/reassign",
            new { technicianId = secondId, reason = "Thợ cũ bận." }, _owner));

        Assert.Equal(MaintenanceRequestStatus.Assigned, Str(reassigned, "status"));
        Assert.Equal(secondId, Id(reassigned.GetProperty("currentAssignment"), "technicianId"));
        var statuses = reassigned.GetProperty("assignments").EnumerateArray().Select(a => Str(a, "status")).ToList();
        Assert.Equal([AssignmentStatus.Reassigned, AssignmentStatus.Active], statuses);
        var stale = await _client.PostForm($"/api/v1/maintenance/tasks/{oldTask}/progress", first,
            new Dictionary<string, string?> { ["note"] = "Vẫn làm tiếp." });
        Assert.Equal("TASK_CLOSED", await Code(stale));
        var firstTasks = await Data(await _client.Get("/api/v1/maintenance/tasks/mine", first));
        Assert.DoesNotContain(firstTasks.EnumerateArray(), t => Id(t) == oldTask);

        var newTask = TaskId(reassigned);
        Assert.Equal("TASK_NOT_ACCEPTED", await Code(await Complete(newTask, second)));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{newTask}/accept", new { durationMinutes = 120 }, second));
        var done = await Data(await Complete(newTask, second));
        Assert.Equal(TaskProgress.Completed, Str(done, "progress"));

        var afterCompletion = await _client.Post($"/api/v1/maintenance/assignments/{Id(done, "assignmentId")}/reassign",
            new { technicianId = firstId }, _owner);
        Assert.Equal("ASSIGNMENT_COMPLETED", await Code(afterCompletion));
        var cancelCompleted = await _client.Post($"/api/v1/maintenance/assignments/{Id(done, "assignmentId")}/cancel", new { }, _owner);
        Assert.Equal("ASSIGNMENT_COMPLETED", await Code(cancelCompleted));
    }

    [Fact]
    public async Task CancellingAnAssignmentReturnsTheRequestToPending()
    {
        var id = Id(await CreateRequest());
        var (technicianId, technician) = await AddTechnician();
        var assigned = await Assign(id, technicianId);

        var cancelled = await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/cancel",
            new { reason = "Chủ nhà tự xử lý." }, _owner));

        Assert.Equal(MaintenanceRequestStatus.Pending, Str(cancelled, "status"));
        Assert.Equal(JsonValueKind.Null, cancelled.GetProperty("currentAssignment").ValueKind);
        Assert.Equal(TaskProgress.Cancelled, Str(cancelled.GetProperty("assignments")[0], "taskProgress"));
        var board = await Data(await _client.Get("/api/v1/maintenance/board", _owner));
        Assert.Contains(board.EnumerateArray(), r => Id(r) == id);
        var accept = await _client.Post($"/api/v1/maintenance/tasks/{TaskId(assigned)}/accept", new { durationMinutes = 120 }, technician);
        Assert.Equal("TASK_CLOSED", await Code(accept));
    }

    /// <summary>Titles of the in-app notifications of <paramref name="token"/>'s user about <paramref name="requestId"/>.</summary>
    private async Task<List<string>> NotificationTitles(string token, Guid requestId) =>
        (await Data(await _client.Get("/api/v1/notifications", token))).EnumerateArray()
            .Where(n => n.GetProperty("referenceId").ValueKind == JsonValueKind.String && Id(n, "referenceId") == requestId)
            .Select(n => Str(n, "title"))
            .ToList();

    [Fact]
    public async Task BoardShowsHowManyPhotosEachPendingRequestHas()
    {
        var id = Id(await Data(await PostRequest(title: "Board có ảnh", images: 3), HttpStatusCode.Created));

        var board = await Data(await _client.Get("/api/v1/maintenance/board", _owner));

        Assert.Equal(3, board.EnumerateArray().Single(r => Id(r) == id).GetProperty("reportImageCount").GetInt32());
    }

    [Fact]
    public async Task AssignmentChangesNotifyTheTechniciansAndTheResident()
    {
        var id = Id(await CreateRequest("Thông báo phân công"));
        var (firstId, first) = await AddTechnician();
        var (secondId, second) = await AddTechnician();

        var assigned = await Assign(id, firstId);
        Assert.Contains("Bạn được giao việc", await NotificationTitles(first, id));
        Assert.Contains("Yêu cầu sửa chữa đã được phân công", await NotificationTitles(_resident, id));

        var reassigned = await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/reassign",
            new { technicianId = secondId }, _owner));
        Assert.Contains("Công việc đã được chuyển giao", await NotificationTitles(first, id));
        Assert.Contains("Bạn được giao việc", await NotificationTitles(second, id));
        Assert.Contains("Đã đổi kỹ thuật viên phụ trách", await NotificationTitles(_resident, id));

        await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(reassigned)}/cancel",
            new { reason = "Chủ nhà tự sửa." }, _owner));
        Assert.Contains("Công việc đã bị hủy phân công", await NotificationTitles(second, id));
        Assert.Contains("Yêu cầu đang chờ phân công lại", await NotificationTitles(_resident, id));
    }

    [Fact]
    public async Task CancellingAnAssignmentIsWrittenToTheAuditLog()
    {
        var created = await CreateRequest("Audit huỷ phân công");
        var id = Id(created);
        var (technicianId, _) = await AddTechnician();
        var assigned = await Assign(id, technicianId);

        await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/cancel",
            new { reason = "Giao nhầm người." }, _owner));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entry = Assert.Single(await db.AuditLogs
            .Where(a => a.EntityId == id.ToString() && a.Action == "MAINTENANCE_ASSIGNMENT_CANCELLED").ToListAsync());
        Assert.Equal(DatabaseInitializer.DemoIds.Owner, entry.ActorUserId);
        Assert.Contains("Giao nhầm người.", entry.Detail ?? string.Empty);
    }

    [Fact]
    public async Task AssignmentNotificationsFollowTheRecipientsPreferences()
    {
        // Second resident turns off in-app maintenance notifications (UC-90).
        var resident2 = await factory.TokenAsync(_client, MaintenanceApiFactory.Resident2Email);
        await Data(await _client.Put("/api/v1/notifications/preferences",
            new { preferences = new[] { new { type = "Maintenance", inApp = false, push = false, email = false } } }, resident2));
        var id = Id(await Data(await PostRequest(token: resident2, title: "Không muốn nhận thông báo"), HttpStatusCode.Created));
        var (technicianId, technician) = await AddTechnician();

        await Assign(id, technicianId);

        Assert.Empty(await NotificationTitles(resident2, id));
        Assert.Contains("Bạn được giao việc", await NotificationTitles(technician, id));
    }

    [Fact]
    public async Task PushFailureDoesNotUndoTheAssignment()
    {
        // CR12 (AC-05 of UC-52 / UC-53): the business action commits even when notification delivery fails.
        using var failing = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPushSender>();
            services.AddSingleton<IPushSender, FailingPushSender>();
        }));
        using var client = failing.CreateClient();
        var id = Id(await CreateRequest("Push lỗi"));
        var (technicianId, technician) = await AddTechnician();

        var response = await client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId }, _owner);

        var assigned = await Data(response);
        Assert.Equal(MaintenanceRequestStatus.Assigned, Str(assigned, "status"));
        Assert.Contains("Bạn được giao việc", await NotificationTitles(technician, id));
    }

    [Fact]
    public async Task AcceptCompleteAndAssessmentNotifyAfterTheChangeIsCommitted()
    {
        var id = Id(await CreateRequest("Thông báo hoàn thành"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));

        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        Assert.Contains("Kỹ thuật viên đã nhận việc", await NotificationTitles(_owner, id));
        Assert.Contains("Kỹ thuật viên đã nhận việc", await NotificationTitles(_resident, id));

        await Data(await Complete(taskId, technician));
        Assert.Contains("Yêu cầu sửa chữa đã hoàn thành", await NotificationTitles(_owner, id));
        Assert.Contains("Yêu cầu sửa chữa đã hoàn thành", await NotificationTitles(_resident, id));

        // UC-64: the resident is told their share without promising an automatic charge on the monthly dues.
        await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment", new { costParty = "Resident", materialCost = 300000, note = "Cư dân làm hỏng." }, _owner));
        Assert.Contains("Xác nhận chi phí sửa chữa", await NotificationTitles(_resident, id));
        await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment/resident-response",
            new { decision = "Agree", residentShare = 300000 }, _resident));
        Assert.Contains("Cư dân xác nhận chi phí sửa chữa", await NotificationTitles(_owner, id));
        var notices = (await Data(await _client.Get("/api/v1/notifications", _resident))).EnumerateArray()
            .Where(n => n.GetProperty("referenceId").ValueKind == JsonValueKind.String && Id(n, "referenceId") == id)
            .ToList();
        var cost = Assert.Single(notices, n => Str(n, "title") == "Xác nhận chi phí sửa chữa");
        Assert.Contains("300.000 đ", Str(cost, "content"));
        Assert.DoesNotContain("kỳ thanh toán", Str(cost, "content"));
    }

    [Fact]
    public async Task RoomHistoryIsVisibleToTheOccupyingResidentAndTheTechniciansWhoWorkedThere()
    {
        var id = Id(await CreateRequest("Lịch sử phòng"));
        var (technicianId, technician) = await AddTechnician();
        var (_, stranger) = await AddTechnician();
        await Assign(id, technicianId);
        var resident2 = await factory.TokenAsync(_client, MaintenanceApiFactory.Resident2Email);
        var a101 = $"/api/v1/rooms/{MaintenanceApiFactory.RoomA101}/maintenance-history";

        Assert.Contains((await Data(await _client.Get(a101, _resident))).EnumerateArray(), r => Id(r) == id);
        Assert.Contains((await Data(await _client.Get(a101, technician))).EnumerateArray(), r => Id(r) == id);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get(a101, resident2)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get(a101, stranger)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.Get($"/api/v1/rooms/{MaintenanceApiFactory.RoomA102}/maintenance-history", _resident)).StatusCode);
    }

    [Fact]
    public async Task RoomHistoryHidesTheDescriptionOfRequestsReportedByOthers()
    {
        var mine = Id(await CreateRequest("Tôi báo"));
        var other = Id(await CreateRequest("Người khác báo"));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var resident2 = await db.Set<Resident>().SingleAsync(r => r.Email == MaintenanceApiFactory.Resident2Email);
            db.Entry((await db.Set<MaintenanceRequest>().FindAsync(other))!).Property(r => r.ResidentId).CurrentValue = resident2.Id;
            await db.SaveChangesAsync();
        }
        var path = $"/api/v1/rooms/{MaintenanceApiFactory.RoomA101}/maintenance-history";

        var seen = (await Data(await _client.Get(path, _resident))).EnumerateArray().ToDictionary(r => Id(r), r => r.GetProperty("description").GetString());
        Assert.NotEqual("", seen[mine]);
        Assert.Equal("", seen[other]);
        var owner = (await Data(await _client.Get(path, _owner))).EnumerateArray().ToDictionary(r => Id(r), r => r.GetProperty("description").GetString());
        Assert.NotEqual("", owner[other]);
    }

    [Fact]
    public async Task TechnicianStatusChangesAreWrittenToTheAuditLog()
    {
        var (technicianId, _) = await AddTechnician();

        await Data(await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Inactive" }, _owner));
        await Data(await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Active" }, _owner));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var actions = await db.AuditLogs.Where(a => a.EntityId == technicianId.ToString())
            .OrderBy(a => a.CreatedAt).Select(a => a.Action).ToListAsync();
        Assert.Equal(["TECHNICIAN_INVITATION_ACCEPTED", "TECHNICIAN_DEACTIVATED", "TECHNICIAN_REACTIVATED"], actions);
    }

    private sealed class FailingPushSender : IPushSender
    {
        public Task SendAsync(Guid userId, string title, string body, CancellationToken cancellationToken) =>
            throw new HttpRequestException("push provider unavailable");
    }

    // ------------------------------------------------------------------ FE-12 task rules
    [Fact]
    public async Task TechnicianCannotWorkOnAnotherTechniciansTask()
    {
        var id = Id(await CreateRequest());
        var (ownerOfTask, _) = await AddTechnician();
        var (_, intruder) = await AddTechnician();
        var taskId = TaskId(await Assign(id, ownerOfTask));

        var view = await _client.Get($"/api/v1/maintenance/tasks/{taskId}", intruder);
        var accept = await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, intruder);

        Assert.Equal(HttpStatusCode.Forbidden, view.StatusCode);
        Assert.Equal("TASK_NOT_ASSIGNED_TO_YOU", await Code(accept));
    }

    [Fact]
    public async Task FailedOutcomeNeedsAReasonAndSendsTheRequestBackForAnotherTechnician()
    {
        var id = Id(await CreateRequest());
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));

        Assert.Equal("MSG02", await Code(await Complete(taskId, technician, outcome: "Failed", failureReason: "Không rõ")));
        Assert.Equal("MSG03", await Code(await Complete(taskId, technician, outcome: "Failed", failureCode: "Tired")));
        // Missing parts say nothing without naming them.
        Assert.Equal("MSG02", await Code(await Complete(taskId, technician, outcome: "Failed", failureCode: "MissingParts")));
        var failed = await Data(await Complete(taskId, technician, outcome: "Failed", failureCode: "MissingParts",
            failureReason: "Máy nén 1HP", result: "Nguồn điện bình thường."));

        Assert.Equal(TaskProgress.Failed, Str(failed, "progress"));
        Assert.Equal("Thiếu linh kiện, vật tư: Máy nén 1HP", Str(failed, "failureReason"));
        Assert.Equal(0, failed.GetProperty("previousRepairs").GetArrayLength());
        Assert.Equal(MaintenanceRequestStatus.Pending, Str(failed, "requestStatus"));
        var resident = await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", _resident));
        Assert.Equal(MaintenanceEventAction.Failed, Str(resident.GetProperty("timeline").EnumerateArray().Last(), "action"));
        Assert.Contains("Sửa chữa không thành công, cần giao thợ khác", await NotificationTitles(_owner, id));

        // The issue is still there: the owner assigns another technician on the same record, which can then be closed.
        Assert.Contains((await Data(await _client.Get("/api/v1/maintenance/board", _owner))).EnumerateArray(), r => Id(r) == id);
        Assert.Equal("INVALID_STATUS", await Code(await _client.Post($"/api/v1/maintenance/history/{id}/assessment", new { costParty = "Owner" }, _owner)));
        var (secondId, second) = await AddTechnician();
        var secondTask = TaskId(await Assign(id, secondId));
        // Before accepting, the next technician sees why the first visit failed, with its photo but without the phone.
        var opened = await Data(await _client.Get($"/api/v1/maintenance/tasks/{secondTask}", second));
        var previous = Assert.Single(opened.GetProperty("previousRepairs").EnumerateArray());
        Assert.Equal("MissingParts", Str(previous, "failureCode"));
        Assert.Equal("Thiếu linh kiện, vật tư: Máy nén 1HP", Str(previous, "failureReason"));
        Assert.Equal("Nguồn điện bình thường.", Str(previous, "result"));
        Assert.False(previous.TryGetProperty("technicianPhone", out _));
        var photo = Id(Assert.Single(previous.GetProperty("attachments").EnumerateArray()));
        Assert.Equal(HttpStatusCode.OK, (await _client.Get($"/api/v1/maintenance/requests/{id}/attachments/{photo}", second)).StatusCode);
        var earlier = (await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", second))).GetProperty("assignments")[0];
        Assert.Equal(string.Empty, Str(earlier, "technicianPhone"));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{secondTask}/accept", new { durationMinutes = 120 }, second));

        // The reason is enough: no detail and no result needed.
        var reasonOnly = await Data(await Complete(secondTask, second, outcome: "Failed", failureCode: "NeedsReplacement", result: null));
        Assert.Equal("Hỏng nặng, cần thay thiết bị mới", Str(reasonOnly, "failureReason"));
        Assert.Equal(JsonValueKind.Null, reasonOnly.GetProperty("result").ValueKind);
        Assert.Equal("Hỏng nặng, cần thay thiết bị mới", Str(reasonOnly.GetProperty("progressNotes").EnumerateArray().Last(), "note"));
        var (thirdId, third) = await AddTechnician();
        var thirdTask = TaskId(await Assign(id, thirdId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{thirdTask}/accept", new { durationMinutes = 120 }, third));
        Assert.Equal(2, (await Data(await Complete(thirdTask, third))).GetProperty("previousRepairs").GetArrayLength());
        var closed = await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment", new { costParty = "Owner", laborCost = 100000 }, _owner));
        Assert.Equal(MaintenanceRequestStatus.Closed, Str(closed, "status"));
        Assert.Equal(3, closed.GetProperty("assignments").GetArrayLength());
    }

    [Fact]
    public async Task ProgressRequiresAnAcceptedTaskAndANote()
    {
        var id = Id(await CreateRequest());
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));

        var beforeAccept = await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Bắt đầu." });
        Assert.Equal("TASK_NOT_ACCEPTED", await Code(beforeAccept));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        var acceptTwice = await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician);
        Assert.Equal(HttpStatusCode.Conflict, acceptTwice.StatusCode);
        var noNote = await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "   " });
        Assert.Equal("MSG02", await Code(noNote));
    }

    [Fact]
    public async Task AssessmentRequiresACompletedRequestAndAValidShare()
    {
        var id = Id(await CreateRequest());
        var early = await _client.Post($"/api/v1/maintenance/history/{id}/assessment", new { costParty = "Owner" }, _owner);
        Assert.Equal("INVALID_STATUS", await Code(early));

        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        await Data(await Complete(taskId, technician));

        Assert.Equal("MSG02", await Code(await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Shared", laborCost = 200000 }, _owner)));
        Assert.Equal("MSG03", await Code(await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Shared", laborCost = 200000, residentShare = 500000 }, _owner)));
        Assert.Equal("MSG03", await Code(await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Owner", laborCost = -1 }, _owner)));
        // Without a quote the owner enters both amounts.
        var resident = await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Resident", materialCost = 250000, laborCost = 200000, note = "Cư dân làm hỏng." }, _owner));
        Assert.Equal(450000m, resident.GetProperty("assessment").GetProperty("totalCost").GetDecimal());
        Assert.Equal(450000m, resident.GetProperty("assessment").GetProperty("residentShare").GetDecimal());
        // The technician reports no amount any more.
        Assert.Equal(JsonValueKind.Null, resident.GetProperty("assignments")[0].GetProperty("materialCost").ValueKind);
    }

    [Fact]
    public async Task OwnerRecordsWhetherTheResidentShareWasCollectedOrWaived()
    {
        async Task<Guid> AssessedRequest(string title, object assessment)
        {
            var id = Id(await CreateRequest(title));
            var (technicianId, technician) = await AddTechnician();
            var taskId = TaskId(await Assign(id, technicianId));
            await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
            await Data(await Complete(taskId, technician));
            var assessed = await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment", assessment, _owner));
            if (Str(assessed.GetProperty("assessment"), "shareStatus") == ResidentShareStatus.Awaiting)
            {
                await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment/resident-response",
                    new { decision = "Agree" }, _resident));
            }
            return id;
        }
        Task<HttpResponseMessage> Settle(Guid id, string outcome, string? note = null, string? token = null) =>
            _client.Post($"/api/v1/maintenance/history/{id}/resident-share", new { outcome, note }, token ?? _owner);
        async Task<JsonElement> Row(Guid id) =>
            (await Data(await _client.Get("/api/v1/maintenance/requests", _owner))).EnumerateArray().Single(r => Str(r, "id") == id.ToString());

        var shared = await AssessedRequest("Cư dân chịu một phần", new { costParty = "Shared", laborCost = 300000, residentShare = 100000, note = "Cư dân làm hỏng." });
        Assert.Equal(100000m, (await Row(shared)).GetProperty("residentShareDue").GetDecimal());
        Assert.Equal("MSG02", await Code(await Settle(shared, "Waived")));
        Assert.Equal("MSG03", await Code(await Settle(shared, "Paid")));
        Assert.Equal(HttpStatusCode.Forbidden, (await Settle(shared, "Collected", token: _resident)).StatusCode);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await Settle(shared, "Collected", token: otherOwner)).StatusCode);

        var collected = await Data(await Settle(shared, "Collected", "Tiền mặt"));
        Assert.Equal(ResidentShareStatus.Collected, Str(collected.GetProperty("assessment"), "shareStatus"));
        Assert.Contains(collected.GetProperty("timeline").EnumerateArray(), e => Str(e, "action") == MaintenanceEventAction.ShareCollected);
        Assert.Equal(JsonValueKind.Null, (await Row(shared)).GetProperty("residentShareDue").ValueKind);
        Assert.Equal("INVALID_STATUS", await Code(await Settle(shared, "Waived", "Đổi ý")));

        var waived = await AssessedRequest("Chủ nhà miễn", new { costParty = "Resident", laborCost = 200000, note = "Cư dân làm hỏng." });
        Assert.Equal(ResidentShareStatus.Waived,
            Str((await Data(await Settle(waived, "Waived", "Cư dân mới, hỗ trợ lần đầu"))).GetProperty("assessment"), "shareStatus"));

        var ownerPays = await AssessedRequest("Chủ nhà chịu", new { costParty = "Owner", laborCost = 200000 });
        Assert.Equal("INVALID_STATUS", await Code(await Settle(ownerPays, "Collected")));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        Assert.Single(await db.AuditLogs.Where(a => a.EntityId == shared.ToString() && a.Action == "MAINTENANCE_RESIDENT_SHARE_COLLECTED").ToListAsync());
        Assert.Single(await db.AuditLogs.Where(a => a.EntityId == waived.ToString() && a.Action == "MAINTENANCE_RESIDENT_SHARE_WAIVED").ToListAsync());
    }

    [Fact]
    public async Task TechnicianReportsNoAmountWhenCompleting()
    {
        var id = Id(await CreateRequest("Không báo tiền khi hoàn thành"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));

        // Amount fields sent by an older client are ignored.
        var done = await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician,
            new Dictionary<string, string?> { ["outcome"] = "Success", ["result"] = "Siết lại ốc.", ["materialCost"] = "999000", ["laborCost"] = "999000" }, images: 1));

        Assert.Equal(TaskProgress.Completed, Str(done, "progress"));
        Assert.Equal(JsonValueKind.Null, done.GetProperty("materialCost").ValueKind);
        Assert.Equal(JsonValueKind.Null, done.GetProperty("laborCost").ValueKind);
        var assessed = await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment", new { costParty = "Owner" }, _owner));
        Assert.Equal(0m, assessed.GetProperty("assessment").GetProperty("totalCost").GetDecimal());
    }

    // ------------------------------------------------------------------ quotes: agree the price before the repair
    [Fact]
    public async Task OwnerCanRequireAnApprovedQuoteBeforeWorkStarts()
    {
        var id = Id(await CreateRequest("Cần báo giá trước"));
        var (technicianId, technician) = await AddTechnician();
        var assigned = await AssignWithQuote(id, technicianId);
        var taskId = TaskId(assigned);
        Assert.True(assigned.GetProperty("currentAssignment").GetProperty("quoteRequired").GetBoolean());
        Assert.Equal(400000m, assigned.GetProperty("currentAssignment").GetProperty("costLimit").GetDecimal());
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));

        // No quote yet: progress and completion are blocked.
        var progress = await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Bắt đầu sửa." });
        Assert.Equal(HttpStatusCode.Conflict, progress.StatusCode);
        Assert.Equal("QUOTE_REQUIRED", await Code(progress));
        Assert.Equal("QUOTE_REQUIRED", await Code(await Complete(taskId, technician)));

        // A quote waiting for the owner does not unlock the work; the owner sees it with the limit.
        var sent = await Data(await SubmitQuote(taskId, technician));
        Assert.Equal(QuoteStatus.Pending, Str(sent.GetProperty("quotes")[0], "status"));
        Assert.Equal(250000m, sent.GetProperty("quotes")[0].GetProperty("totalCost").GetDecimal());
        Assert.Equal("QUOTE_NOT_APPROVED", await Code(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Bắt đầu." })));
        Assert.Contains("Báo giá mới cần duyệt", await NotificationTitles(_owner, id));

        // Rejecting needs a reason; a rejected quote still blocks until a new one is approved.
        var quoteId = await OwnerQuoteId(id);
        Assert.Equal("MSG02", await Code(await Decide(quoteId, "Reject")));
        await Data(await Decide(quoteId, "Reject", "Giá vật tư cao quá."));
        Assert.Contains("Báo giá bị từ chối", await NotificationTitles(technician, id));
        Assert.Equal("QUOTE_NOT_APPROVED", await Code(await Complete(taskId, technician)));
        Assert.Equal("INVALID_STATUS", await Code(await Decide(quoteId, "Approve")));

        // Resubmit and approve: the work can start.
        await Data(await SubmitQuote(taskId, technician, materialCost: 100000, laborCost: 100000, note: "Dùng ổ cắm loại thường."));
        var second = await OwnerQuoteId(id, 1);
        await Data(await Decide(second, "Approve", "Đồng ý."));
        Assert.Contains("Báo giá đã được duyệt", await NotificationTitles(technician, id));
        var working = await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Đang thay ổ cắm." }));
        Assert.Equal(TaskProgress.InProgress, Str(working, "progress"));
        Assert.Equal(TaskProgress.Completed, Str(await Data(await Complete(taskId, technician)), "progress"));
    }

    [Fact]
    public async Task AssessmentDefaultsToTheApprovedQuoteAndAnyDifferenceNeedsANote()
    {
        var id = Id(await CreateRequest("Chốt theo báo giá"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await AssignWithQuote(id, technicianId, costLimit: null));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        await Data(await SubmitQuote(taskId, technician));
        await Data(await Decide(await OwnerQuoteId(id), "Approve"));
        await Data(await Complete(taskId, technician));

        // A different final amount without a note is refused; the approved quote stays the reference.
        var different = await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Owner", materialCost = 120000 }, _owner);
        Assert.Equal("MSG02", await Code(different));
        var assessed = await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Shared", residentShare = 100000, note = "Cư dân làm hỏng." }, _owner));

        var assessment = assessed.GetProperty("assessment");
        Assert.Equal(150000m, assessment.GetProperty("materialCost").GetDecimal());
        Assert.Equal(100000m, assessment.GetProperty("laborCost").GetDecimal());
        Assert.Equal(250000m, assessment.GetProperty("totalCost").GetDecimal());
        Assert.Equal(100000m, assessment.GetProperty("residentShare").GetDecimal());
    }

    [Fact]
    public async Task TechnicianMaySendAQuoteEvenWhenNoneIsRequiredWithoutBlockingTheWork()
    {
        var id = Id(await CreateRequest("Báo giá tự nguyện"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await Assign(id, technicianId));

        Assert.Equal("TASK_NOT_ACCEPTED", await Code(await SubmitQuote(taskId, technician)));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        await Data(await SubmitQuote(taskId, technician));
        Assert.Equal("QUOTE_PENDING", await Code(await SubmitQuote(taskId, technician)));

        var working = await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Làm trước, chủ nhà duyệt sau." }));
        Assert.Equal(TaskProgress.InProgress, Str(working, "progress"));
    }

    [Fact]
    public async Task OwnerListFlagsRequestsWhoseQuoteWaitsForADecisionButTheResidentListDoesNot()
    {
        var id = Id(await CreateRequest("Báo giá chờ duyệt"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await AssignWithQuote(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));

        async Task<bool> Flag(string token) =>
            (await Data(await _client.Get("/api/v1/maintenance/requests", token))).EnumerateArray()
            .Single(r => Str(r, "id") == id.ToString()).GetProperty("hasPendingQuote").GetBoolean();

        async Task<bool> TaskFlag() =>
            (await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician))).EnumerateArray()
            .Single(t => Str(t, "id") == taskId.ToString()).GetProperty("hasPendingQuote").GetBoolean();

        Assert.False(await Flag(_owner));
        Assert.False(await TaskFlag());
        await Data(await SubmitQuote(taskId, technician));
        Assert.True(await Flag(_owner));
        Assert.True(await TaskFlag());
        Assert.False(await Flag(_resident));

        await Data(await Decide(await OwnerQuoteId(id), "Approve"));
        Assert.False(await Flag(_owner));
        Assert.False(await TaskFlag());
    }

    [Fact]
    public async Task QuoteInputIsValidatedAndOnlyTheAssignedTechnicianAndTheOwnerCanUseIt()
    {
        var id = Id(await CreateRequest("Kiểm tra báo giá"));
        var (technicianId, technician) = await AddTechnician();
        var (_, intruder) = await AddTechnician();
        var taskId = TaskId(await AssignWithQuote(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));

        Assert.Equal("MSG03", await Code(await SubmitQuote(taskId, technician, materialCost: 0, laborCost: 0)));
        Assert.Equal("MSG03", await Code(await SubmitQuote(taskId, technician, materialCost: -5)));
        Assert.Equal("MSG02", await Code(await SubmitQuote(taskId, technician, note: " ")));
        Assert.Equal("TASK_NOT_ASSIGNED_TO_YOU", await Code(await SubmitQuote(taskId, intruder)));
        Assert.Equal(HttpStatusCode.Forbidden, (await SubmitQuote(taskId, _owner)).StatusCode);

        await Data(await SubmitQuote(taskId, technician));
        var quoteId = await OwnerQuoteId(id);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision",
            new { decision = "Approve" }, otherOwner)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision",
            new { decision = "Approve" }, technician)).StatusCode);
        Assert.Equal("MSG03", await Code(await Decide(quoteId, "Maybe")));
    }

    [Fact]
    public async Task ReassigningLapsesAPendingQuoteAndTheResidentNeverSeesThePriceAgreement()
    {
        var id = Id(await CreateRequest("Giao lại khi đang báo giá"));
        var (firstId, first) = await AddTechnician();
        var (secondId, _) = await AddTechnician();
        var assigned = await AssignWithQuote(id, firstId);
        var taskId = TaskId(assigned);
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, first));
        await Data(await SubmitQuote(taskId, first));
        var quoteId = await OwnerQuoteId(id);

        // The resident sees neither the quote nor the limit nor the quote events on the timeline.
        var asResident = await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", _resident));
        Assert.Equal(0, asResident.GetProperty("quotes").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, asResident.GetProperty("currentAssignment").GetProperty("costLimit").ValueKind);
        Assert.DoesNotContain(asResident.GetProperty("timeline").EnumerateArray(), e => Str(e, "action").StartsWith("Quote", StringComparison.Ordinal));

        var reassigned = await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/reassign",
            new { technicianId = secondId, quoteRequired = true }, _owner));

        Assert.Equal(QuoteStatus.Cancelled, Str(reassigned.GetProperty("quotes")[0], "status"));
        Assert.Equal("INVALID_STATUS", await Code(await Decide(quoteId, "Approve")));
    }

    [Fact]
    public async Task QuoteDecisionsAreWrittenToTheAuditLog()
    {
        var id = Id(await CreateRequest("Audit báo giá"));
        var (technicianId, technician) = await AddTechnician();
        var taskId = TaskId(await AssignWithQuote(id, technicianId));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        await Data(await SubmitQuote(taskId, technician));

        await Data(await Decide(await OwnerQuoteId(id), "Approve"));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var entry = Assert.Single(await db.AuditLogs.Where(a => a.EntityId == id.ToString() && a.Action == "MAINTENANCE_QUOTE_APPROVED").ToListAsync());
        Assert.Equal(DatabaseInitializer.DemoIds.Owner, entry.ActorUserId);
    }

    // ------------------------------------------------------------------ FE-14 technician management
    [Fact]
    public async Task AddingATechnicianOnlySendsAnInvitation()
    {
        // Name, phone and specialty sent with the form are ignored: the technician enters their own profile when accepting.
        var technicianAccount = await factory.CreateUserAsync(UserRoles.Technician);
        var before = (await Data(await _client.Get("/api/v1/technicians", _owner))).GetArrayLength();
        var added = await Data(await _client.Post("/api/v1/technicians",
            new { email = technicianAccount, fullName = "Thợ C", phone = NewPhone(), specialty = "General" }, _owner), HttpStatusCode.Created);
        Assert.True(added.GetProperty("existingAccount").GetBoolean());
        Assert.Equal(before, (await Data(await _client.Get("/api/v1/technicians", _owner))).GetArrayLength());
    }

    [Fact]
    public async Task TechnicianListDetailsAndUpdateKeepHistory()
    {
        var id = Id(await CreateRequest());
        var (technicianId, technicianToken) = await AddTechnician("Refrigeration");
        await Assign(id, technicianId);

        var list = await Data(await _client.Get("/api/v1/technicians?specialty=refrigeration&status=active", _owner));
        var listed = Assert.Single(list.EnumerateArray(), t => Id(t) == technicianId);
        Assert.Equal(1, listed.GetProperty("openTaskCount").GetInt32());
        var details = await Data(await _client.Get($"/api/v1/technicians/{technicianId}", _owner));
        Assert.Contains(details.GetProperty("openAssignments").EnumerateArray(), a => Id(a, "requestId") == id);

        // UC-67: the technician updates their own profile; the assignment keeps pointing at the same entry.
        await Data(await _client.Put("/api/v1/profile",
            new { displayName = "Nguyễn Văn Lạnh", phone = NewPhone(), specialty = "HVAC" }, technicianToken));
        Assert.Equal("HVAC", Str((await Data(await _client.Get($"/api/v1/technicians/{technicianId}", _owner))).GetProperty("technician"), "specialty"));
        var request = await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", _owner));
        Assert.Equal("Nguyễn Văn Lạnh", Str(request.GetProperty("currentAssignment"), "technicianName"));

        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/technicians/{technicianId}", otherOwner)).StatusCode);
    }

    [Fact]
    public async Task DeactivationIsBlockedByOpenWorkAndReactivationNeedsNothingElse()
    {
        var id = Id(await CreateRequest());
        var (technicianId, technician) = await AddTechnician();
        var assigned = await Assign(id, technicianId);

        var blocked = await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Inactive" }, _owner);
        Assert.Equal("TECHNICIAN_HAS_OPEN_TASKS", await Code(blocked));

        await Data(await _client.Post($"/api/v1/maintenance/assignments/{AssignmentId(assigned)}/cancel", new { }, _owner));
        var inactive = await Data(await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Inactive" }, _owner));
        Assert.Equal(ActiveStatus.Inactive, Str(inactive.GetProperty("technician"), "status"));
        var picker = await Data(await _client.Get("/api/v1/technicians/available", _owner));
        Assert.DoesNotContain(picker.EnumerateArray(), t => Id(t) == technicianId);
        Assert.Equal("TECHNICIAN_INACTIVE", await Code(await _client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId }, _owner)));

        var active = await Data(await _client.Post($"/api/v1/technicians/{technicianId}/status", new { status = "Active" }, _owner));
        Assert.Equal(ActiveStatus.Active, Str(active.GetProperty("technician"), "status"));

        // UC-68: availability is the technician's own switch and does not touch existing work.
        var me = await Data(await _client.Put("/api/v1/technicians/me/availability", new { availability = "off" }, technician));
        Assert.Equal(TechnicianAvailability.Off, Str(me, "availability"));
        var profile = await Data(await _client.Get("/api/v1/technicians/me", technician));
        Assert.Equal(technicianId, Id(Assert.Single(profile.GetProperty("teams").EnumerateArray()), "technicianId"));
        Assert.Equal(TechnicianAvailability.Off, Str(profile, "availability"));
        Assert.Equal("MSG03", await Code(await _client.Put("/api/v1/technicians/me/availability", new { availability = "Sleeping" }, technician)));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.Put("/api/v1/technicians/me/availability", new { availability = "Off" }, _owner)).StatusCode);
    }
}
