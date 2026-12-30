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
/// The owner rejects a request or corrects its priority; a successful repair needs a photo.
/// </summary>
public sealed class MaintenanceRequestControlTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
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

    private async Task<Guid> CreateRequest(string title, string priority = "Medium") =>
        Id(await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, new Dictionary<string, string?>
        {
            ["category"] = "Plumbing", ["title"] = title, ["description"] = "Vòi nước rỉ.", ["priority"] = priority,
        }, 1), HttpStatusCode.Created));

    private async Task<(Guid TaskId, string Technician)> AssignAndAccept(Guid requestId)
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var token = await factory.TokenAsync(_client, email);
        // FE-14: the owner invites the account by email and the technician accepts after signing in.
        await Data(await _client.Post("/api/v1/technicians", new { email }, _owner), HttpStatusCode.Created);
        var invitation = (await Data(await _client.Get("/api/v1/technician-invitations/mine", token))).EnumerateArray().First();
        var technicianId = (await Data(await _client.Post($"/api/v1/technician-invitations/{invitation.GetProperty("id").GetGuid()}/accept",
            new { phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), specialty = "Plumbing" }, token))).GetProperty("technicianId").GetGuid();
        var assigned = await Data(await _client.Post($"/api/v1/maintenance/requests/{requestId}/assign",
            new { technicianId }, _owner));
        var taskId = Id(assigned.GetProperty("currentAssignment"), "taskId");
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, token));
        return (taskId, token);
    }

    private Task<HttpResponseMessage> Complete(Guid taskId, string technician, int images = 1) =>
        _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician, new Dictionary<string, string?>
        {
            ["outcome"] = "Success", ["result"] = "Đã thay ron vòi nước.",
        }, images);

    private async Task<List<string>> NotificationTitles(string token, Guid requestId) =>
        (await Data(await _client.Get("/api/v1/notifications", token))).EnumerateArray()
            .Where(n => n.GetProperty("referenceId").ValueKind == JsonValueKind.String && n.GetProperty("referenceId").GetGuid() == requestId)
            .Select(n => Str(n, "title"))
            .ToList();

    [Fact]
    public async Task OwnerRejectsAPendingRequestWithAReason()
    {
        var id = await CreateRequest("Báo trùng");
        Task<HttpResponseMessage> Reject(string? reason, string? token = null) =>
            _client.Post($"/api/v1/maintenance/requests/{id}/reject", new { reason }, token ?? _owner);

        Assert.Equal("MSG02", await Code(await Reject(null)));
        Assert.Equal(HttpStatusCode.Forbidden, (await Reject("Không", _resident)).StatusCode);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        Assert.Equal(HttpStatusCode.NotFound, (await Reject("Không", otherOwner)).StatusCode);

        var rejected = await Data(await Reject("Đã có yêu cầu YC trước cho cùng sự cố."));
        Assert.Equal(MaintenanceRequestStatus.Rejected, Str(rejected, "status"));
        Assert.Equal("Đã có yêu cầu YC trước cho cùng sự cố.", Str(rejected, "cancelReason"));
        Assert.Equal(MaintenanceEventAction.Rejected, Str(rejected.GetProperty("timeline").EnumerateArray().Last(), "action"));
        Assert.Contains("Yêu cầu sửa chữa bị từ chối", await NotificationTitles(_resident, id));

        // Finished: no second rejection, and the resident can no longer edit or cancel it.
        Assert.Equal("INVALID_STATUS", await Code(await Reject("Lần nữa")));
        Assert.Equal("INVALID_STATUS", await Code(await _client.Post($"/api/v1/maintenance/requests/{id}/cancel", new { }, _resident)));

        // A request a technician is already working on cannot be rejected.
        var assignedId = await CreateRequest("Đang sửa");
        await AssignAndAccept(assignedId);
        Assert.Equal("INVALID_STATUS", await Code(await _client.Post($"/api/v1/maintenance/requests/{assignedId}/reject", new { reason = "Không" }, _owner)));
    }

    [Fact]
    public async Task ASuccessfulRepairNeedsAPhoto()
    {
        var id = await CreateRequest("Vòi nước rỉ");
        var (taskId, technician) = await AssignAndAccept(id);

        Assert.Equal("MSG02", await Code(await Complete(taskId, technician, images: 0)));
        var done = await Data(await Complete(taskId, technician));
        Assert.Equal(MaintenanceRequestStatus.Completed, Str(done, "requestStatus"));
    }

    [Fact]
    public async Task OwnerCorrectsThePriorityWhileTheRequestIsOpen()
    {
        var id = await CreateRequest("Ưu tiên quá cao", "Urgent");
        Task<HttpResponseMessage> Change(string? priority, string? token = null, string? reason = null) =>
            _client.Post($"/api/v1/maintenance/requests/{id}/priority", new { priority, reason }, token ?? _owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await Change("Medium", _resident)).StatusCode);
        Assert.Equal("MSG03", await Code(await Change("Soon")));
        Assert.Equal("MSG03", await Code(await Change("Low", reason: "Không còn dùng.")));   // three levels only
        Assert.Equal("MSG02", await Code(await Change("Medium")));                            // lowering needs a reason
        Assert.Equal("MSG02", await Code(await Change("Medium", reason: "  ")));
        var changed = await Data(await Change("Medium", reason: "Phòng còn đèn khác."));
        Assert.Equal("Medium", Str(changed, "priority"));
        var entry = changed.GetProperty("timeline").EnumerateArray().Last();
        Assert.Equal(MaintenanceEventAction.PriorityChanged, Str(entry, "action"));
        Assert.Equal("Từ Khẩn cấp sang Bình thường. Lý do: Phòng còn đèn khác.", Str(entry, "note"));

        // Same value: nothing is written.
        var again = await Data(await Change("medium"));
        Assert.Equal(changed.GetProperty("timeline").GetArrayLength(), again.GetProperty("timeline").GetArrayLength());

        // Raising needs no reason.
        Assert.Equal("High", Str(await Data(await Change("High")), "priority"));

        await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/cancel", new { }, _resident));
        Assert.Equal("INVALID_STATUS", await Code(await Change("Urgent")));
    }

    [Fact]
    public async Task TheResidentIsToldWhyThePriorityWasLowered()
    {
        var id = await CreateRequest("Bóng đèn nháy", "Urgent");
        await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/priority", new { priority = "High", reason = "Đèn phụ vẫn sáng." }, _owner));
        await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/priority", new { priority = "Urgent" }, _owner));   // raised: no notice

        Assert.Single(await NotificationTitles(_resident, id), title => title == "Mức ưu tiên của yêu cầu đã được hạ");
        var notice = (await Data(await _client.Get("/api/v1/notifications", _resident))).EnumerateArray()
            .First(n => Str(n, "title") == "Mức ưu tiên của yêu cầu đã được hạ" && Str(n, "content").Contains("Bóng đèn nháy", StringComparison.Ordinal));
        Assert.EndsWith("Bóng đèn nháy: từ Khẩn cấp sang Cao. Lý do: Đèn phụ vẫn sáng.", Str(notice, "content"), StringComparison.Ordinal);
    }

    /// <summary>Requests saved before the levels were reduced to three may still hold Low: they count as normal ones.</summary>
    [Fact]
    public async Task AnOldLowRequestCountsAsNormal()
    {
        var id = await CreateRequest("Bản lề cũ");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            await db.Set<MaintenanceRequest>().Where(r => r.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Priority, MaintenancePriority.Low));
        }

        var normal = await Data(await _client.Get("/api/v1/maintenance/requests?priority=Medium", _owner));
        Assert.Contains(normal.EnumerateArray(), r => Str(r, "id") == id.ToString());

        // Already normal: no reason is asked and nothing is written.
        var same = await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/priority", new { priority = "Medium" }, _owner));
        Assert.DoesNotContain(same.GetProperty("timeline").EnumerateArray(), e => Str(e, "action") == MaintenanceEventAction.PriorityChanged);
        Assert.Equal("MSG03", await Code(await _client.Get("/api/v1/maintenance/requests?priority=Low", _owner)));
    }
}
