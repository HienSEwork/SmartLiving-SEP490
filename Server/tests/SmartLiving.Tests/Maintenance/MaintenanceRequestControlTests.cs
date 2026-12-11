using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmartLiving.Domain.Entities;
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
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { }, token));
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
        Task<HttpResponseMessage> Change(string? priority, string? token = null) =>
            _client.Post($"/api/v1/maintenance/requests/{id}/priority", new { priority }, token ?? _owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await Change("Low", _resident)).StatusCode);
        Assert.Equal("MSG03", await Code(await Change("Soon")));
        var changed = await Data(await Change("Low"));
        Assert.Equal("Low", Str(changed, "priority"));
        var entry = changed.GetProperty("timeline").EnumerateArray().Last();
        Assert.Equal(MaintenanceEventAction.PriorityChanged, Str(entry, "action"));
        Assert.Equal("Từ Khẩn cấp sang Thấp", Str(entry, "note"));

        // Same value: nothing is written.
        var again = await Data(await Change("low"));
        Assert.Equal(changed.GetProperty("timeline").GetArrayLength(), again.GetProperty("timeline").GetArrayLength());

        await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/cancel", new { }, _resident));
        Assert.Equal("INVALID_STATUS", await Code(await Change("High")));
    }
}
