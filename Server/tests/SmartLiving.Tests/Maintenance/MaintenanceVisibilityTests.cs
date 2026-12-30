using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Maintenance;

/// <summary>
/// What a replaced technician may see, editing a request whose preferred time has passed, the priority the owner set, and the
/// cost share of a resident with and without a contract.
/// </summary>
public sealed class MaintenanceVisibilityTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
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

    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("data");
    }

    private static async Task<string> Code(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;

    private static Guid Id(JsonElement element, string property = "id") => element.GetProperty(property).GetGuid();

    private static string Iso(DateTime value) => value.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    private static Dictionary<string, string?> Form(string title, string priority, DateTime? preferredTime)
    {
        var fields = new Dictionary<string, string?>
        {
            ["category"] = "Plumbing", ["title"] = title, ["description"] = "Vòi nước rỉ.", ["priority"] = priority,
        };
        if (preferredTime is { } time)
        {
            fields["preferredTime"] = Iso(time);
        }
        return fields;
    }

    private async Task<JsonElement> Create(string title, string priority = "Medium", DateTime? preferredTime = null) =>
        await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, Form(title, priority, preferredTime), 1));

    private async Task<HttpResponseMessage> Edit(Guid id, string title, string priority = "Medium", DateTime? preferredTime = null)
    {
        using var content = new MultipartFormDataContent();
        foreach (var (key, value) in Form(title, priority, preferredTime))
        {
            content.Add(new StringContent(value!), key);
        }
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/maintenance/requests/{id}") { Content = content };
        request.Headers.Authorization = new("Bearer", _resident);
        return await _client.SendAsync(request);
    }

    private async Task<(Guid Id, string Token)> Technician()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var token = await factory.TokenAsync(_client, email);
        await Data(await _client.Post("/api/v1/technicians", new { email }, _owner));
        var invitation = (await Data(await _client.Get("/api/v1/technician-invitations/mine", token))).EnumerateArray().First();
        var joined = await Data(await _client.Post($"/api/v1/technician-invitations/{Id(invitation)}/accept",
            new { phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), specialty = "Plumbing" }, token));
        return (Id(joined, "technicianId"), token);
    }

    private async Task<JsonElement> Detail(Guid id, string token) => await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", token));

    private async Task WithDb(Func<SmartLivingDbContext, Task> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        await change(db);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task AReplacedTechnicianSeesNothingOfTheNextOne()
    {
        var id = Id(await Create("Đổi thợ"));
        var first = await Technician();
        var second = await Technician();
        var assigned = (await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/assign",
            new { technicianId = first.Id, quoteRequired = true, costLimit = 500000 }, _owner))).GetProperty("currentAssignment");
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{Id(assigned, "taskId")}/accept", new { durationMinutes = 120 }, first.Token));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{Id(assigned, "taskId")}/quote",
            new { materialCost = 100000, laborCost = 1000, note = "Giá thợ một" }, first.Token));
        var next = (await Data(await _client.Post($"/api/v1/maintenance/assignments/{Id(assigned)}/reassign",
            new { technicianId = second.Id, reason = "Thợ bận", costLimit = 777000 }, _owner))).GetProperty("currentAssignment");
        var taskId = Id(next, "taskId");
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, second.Token));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/quote",
            new { materialCost = 123000, laborCost = 1000, note = "Giá thợ hai" }, second.Token));
        var quote = (await Detail(id, _owner)).GetProperty("quotes").EnumerateArray().Last();
        await Data(await _client.Post($"/api/v1/maintenance/quotes/{Id(quote)}/decision", new { decision = "Approve", costParty = "Owner" }, _owner));
        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", second.Token,
            new Dictionary<string, string?> { ["outcome"] = "Success", ["result"] = "Đã thay ron." }, 1));
        await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment", new { costParty = "Owner" }, _owner));

        // The first technician: their own assignment and quote, nothing of the second one.
        var old = await Detail(id, first.Token);
        Assert.Equal(Id(assigned), Id(Assert.Single(old.GetProperty("assignments").EnumerateArray())));
        Assert.Equal(500000, old.GetProperty("assignments")[0].GetProperty("costLimit").GetDecimal());
        Assert.Equal("Giá thợ một", Assert.Single(old.GetProperty("quotes").EnumerateArray()).GetProperty("note").GetString());
        Assert.Equal(JsonValueKind.Null, old.GetProperty("currentAssignment").ValueKind);
        Assert.Equal(JsonValueKind.Null, old.GetProperty("assessment").ValueKind);
        var text = old.ToString();
        Assert.DoesNotContain("Giá thợ hai", text, StringComparison.Ordinal);
        Assert.DoesNotContain("124.000", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Đã thay ron", text, StringComparison.Ordinal);
        Assert.DoesNotContain(next.GetProperty("technicianPhone").GetString()!, text, StringComparison.Ordinal);

        // The second technician: their work in full, the earlier assignment without its price.
        var current = await Detail(id, second.Token);
        Assert.Equal(2, current.GetProperty("assignments").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, current.GetProperty("assignments")[0].GetProperty("costLimit").ValueKind);
        Assert.Equal("Giá thợ hai", Assert.Single(current.GetProperty("quotes").EnumerateArray()).GetProperty("note").GetString());
        Assert.DoesNotContain("Giá thợ một", current.ToString(), StringComparison.Ordinal);
        Assert.NotEqual(JsonValueKind.Null, current.GetProperty("assessment").ValueKind);

        // Photos follow the same rule; the owner sees everything.
        var owner = await Detail(id, _owner);
        Assert.Equal(2, owner.GetProperty("quotes").GetArrayLength());
        var after = Id(owner.GetProperty("timeline").EnumerateArray().SelectMany(e => e.GetProperty("attachments").EnumerateArray()).Single());
        var report = Id(owner.GetProperty("attachments").EnumerateArray().First());
        Task<HttpResponseMessage> Photo(Guid photo, string token) =>
            _client.Get($"/api/v1/maintenance/requests/{id}/attachments/{photo}", token);
        Assert.Equal(HttpStatusCode.NotFound, (await Photo(after, first.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Photo(report, first.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Photo(after, second.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Photo(after, _owner)).StatusCode);
    }

    [Fact]
    public async Task APassedPreferredTimeDoesNotBlockEditing()
    {
        var id = Id(await Create("Giờ đã qua", preferredTime: DateTime.UtcNow.AddDays(1)));
        var passed = DateTime.UtcNow.AddHours(-2);
        await WithDb(async db => db.Entry((await db.Set<MaintenanceRequest>().FindAsync(id))!).Property(r => r.PreferredTime).CurrentValue = passed);

        var edited = await Data(await Edit(id, "Giờ đã qua, sửa chữ", preferredTime: passed));
        Assert.Equal("Giờ đã qua, sửa chữ", edited.GetProperty("title").GetString());

        // A new time still has to be in the future.
        Assert.Equal("MSG03", await Code(await Edit(id, "Giờ khác", preferredTime: passed.AddMinutes(30))));
        var later = await Data(await Edit(id, "Giờ mới", preferredTime: DateTime.UtcNow.AddDays(2)));
        Assert.NotEqual(JsonValueKind.Null, later.GetProperty("preferredTime").ValueKind);
        Assert.Equal(JsonValueKind.Null, (await Data(await Edit(id, "Bỏ giờ"))).GetProperty("preferredTime").ValueKind);
    }

    [Fact]
    public async Task EachUrgentLevelIsAlertedOnce()
    {
        var request = await Create("Đổi qua đổi lại", "Medium");
        var id = Id(request);
        int Alerts() => factory.Zalo.Sent.Count(m =>
            m.Contains(request.GetProperty("requestNo").GetString() + '\n', StringComparison.Ordinal));

        foreach (var (priority, expected) in new[] { ("High", 1), ("Medium", 1), ("High", 1), ("Urgent", 2), ("Medium", 2), ("Urgent", 2), ("High", 2) })
        {
            await Data(await Edit(id, "Đổi qua đổi lại", priority));
            Assert.Equal(expected, Alerts());
        }

        // The owner is told in the app too, once per level.
        var told = (await Data(await _client.Get("/api/v1/notifications", _owner))).EnumerateArray()
            .Where(n => n.GetProperty("title").GetString() == "Yêu cầu sửa chữa cần xử lý sớm" && n.GetProperty("referenceId").GetGuid() == id)
            .Select(n => n.GetProperty("content").GetString()!).ToList();
        Assert.Equal(2, told.Count);
        Assert.Contains(told, c => c.EndsWith("cư dân đã nâng mức ưu tiên lên Khẩn cấp.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheResidentCannotChangeThePriorityTheOwnerSet()
    {
        var created = await Create("Chủ nhà chỉnh mức", "Urgent");
        var id = Id(created);
        Assert.True(created.GetProperty("canChangePriority").GetBoolean());
        await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/priority", new { priority = "Medium", reason = "Không gấp." }, _owner));

        Assert.False((await Detail(id, _resident)).GetProperty("canChangePriority").GetBoolean());
        Assert.Equal("PRIORITY_LOCKED", await Code(await Edit(id, "Nâng lại", "Urgent")));
        Assert.Equal("Sửa chữ thôi", (await Data(await Edit(id, "Sửa chữ thôi", "Medium"))).GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task TheCostNoticeSaysHowTheShareIsPaid(bool onContract, bool agreedBefore)
    {
        var id = Id(await Create("Chi phí cư dân"));
        var technician = await Technician();
        var taskId = Id((await Data(await _client.Post($"/api/v1/maintenance/requests/{id}/assign", new { technicianId = technician.Id }, _owner)))
            .GetProperty("currentAssignment"), "taskId");
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician.Token));
        if (agreedBefore)
        {
            await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/quote",
                new { materialCost = 100000, laborCost = 0, note = "Thay ron." }, technician.Token));
            var quoteId = Id((await Detail(id, _owner)).GetProperty("quotes").EnumerateArray().Single());
            await Data(await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision", new { decision = "Approve", costParty = "Resident" }, _owner));
            await Data(await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/resident-response", new { decision = "Agree", residentShare = 100000 }, _resident));
        }
        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician.Token,
            new Dictionary<string, string?> { ["outcome"] = "Success", ["result"] = "Đã sửa." }, 1));
        await WithDb(async db =>
        {
            // Shares of earlier cases point at the contracts removed here.
            await db.Set<MaintenanceAssessment>().ExecuteUpdateAsync(s => s.SetProperty(a => a.ContractId, (Guid?)null));
            await db.Set<RentalContract>().ExecuteDeleteAsync();
            var request = await db.Set<MaintenanceRequest>().FindAsync(id);
            if (onContract)
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                db.Add(new RentalContract(Guid.NewGuid(), $"HD-{Guid.NewGuid():N}"[..20], MaintenanceApiFactory.MiniHouseId, request!.RoomId,
                    request.ResidentId, today.AddMonths(-1), today.AddMonths(11), 3_500_000, 0, 5, DatabaseInitializer.DemoIds.Owner,
                    DateTime.UtcNow, status: ContractStatus.Active));
            }
        });

        await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment",
            new { costParty = "Resident", materialCost = 100000, laborCost = 0, note = "Cư dân làm hỏng." }, _owner));
        if (agreedBefore)
        {
            // Agreed before the repair: the record closes at once and the resident is told how to pay.
            var notice = (await Data(await _client.Get("/api/v1/notifications", _resident))).EnumerateArray()
                .First(n => n.GetProperty("referenceId").ToString() == id.ToString() && n.GetProperty("title").GetString() == "Chi phí sửa chữa bạn chịu")
                .ToString();
            Assert.Equal(onContract, notice.Contains("khoản thu tháng tới", StringComparison.Ordinal));
            Assert.Equal(!onContract, notice.Contains("trả trực tiếp cho chủ nhà", StringComparison.Ordinal));
            return;
        }
        // Nothing was agreed before the repair, so the resident confirms (BR-38) and the owner is told how to collect.
        await Data(await _client.Post($"/api/v1/maintenance/history/{id}/assessment/resident-response",
            new { decision = "Agree", residentShare = 100000 }, _resident));
        var entry = (await Detail(id, _owner)).GetProperty("timeline").EnumerateArray()
            .Last(e => e.GetProperty("action").GetString() == MaintenanceEventAction.ResidentAgreed).GetProperty("note").GetString()!;
        Assert.Equal(!onContract, entry.Contains("chủ nhà thu trực tiếp", StringComparison.Ordinal));
    }
}
