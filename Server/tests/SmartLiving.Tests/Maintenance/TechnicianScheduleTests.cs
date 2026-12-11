using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmartLiving.Domain.Entities;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Maintenance;

/// <summary>
/// One technician login works for several owners: work they accepted with one owner locks that time (2 hours) for all
/// of them.
/// </summary>
public sealed class TechnicianScheduleTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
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

    private static DateTime InDays(int days, double hours) => DateTime.UtcNow.Date.AddDays(days).AddHours(hours);

    private async Task<Guid> CreateRequest(string priority = "Medium") =>
        (await Data(await _client.PostForm("/api/v1/maintenance/requests", _resident, new Dictionary<string, string?>
        {
            ["category"] = "Plumbing", ["title"] = "Vòi nước rỉ", ["description"] = "Vòi nước rỉ.", ["priority"] = priority,
        }, 1), HttpStatusCode.Created)).GetProperty("id").GetGuid();

    /// <summary>Adds a roster entry for <paramref name="ownerToken"/> and links the technician login through an accepted invitation.</summary>
    private async Task<Guid> AddLinkedTechnician(string ownerToken, string email, string technicianToken)
    {
        await Data(await _client.Post("/api/v1/technicians", new { email }, ownerToken), HttpStatusCode.Created);
        var invitation = (await Data(await _client.Get("/api/v1/technician-invitations/mine", technicianToken))).EnumerateArray().First();
        return (await Data(await _client.Post($"/api/v1/technician-invitations/{invitation.GetProperty("id").GetGuid()}/accept",
            new { phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), specialty = "Plumbing" }, technicianToken)))
            .GetProperty("technicianId").GetGuid();
    }

    private Task<HttpResponseMessage> Assign(Guid requestId, Guid technicianId, DateTime scheduledAt) =>
        _client.Post($"/api/v1/maintenance/requests/{requestId}/assign", new { technicianId, scheduledAt }, _owner);

    private static Guid TaskId(JsonElement detail) => detail.GetProperty("currentAssignment").GetProperty("taskId").GetGuid();

    private Task<HttpResponseMessage> BusySlots(Guid technicianId, DateTime from, DateTime to, string ownerToken) =>
        _client.Get($"/api/v1/maintenance/technicians/{technicianId}/busy-slots"
                    + $"?from={Uri.EscapeDataString(from.ToString("O"))}&to={Uri.EscapeDataString(to.ToString("O"))}", ownerToken);

    [Fact]
    public async Task AcceptedWorkLocksThatTimeForEveryOwner()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        var mine = await AddLinkedTechnician(_owner, email, technician);
        var theirs = await AddLinkedTechnician(otherOwner, email, technician);
        var at = InDays(3, 2);

        var first = await Data(await Assign(await CreateRequest(), mine, at));
        // Not accepted yet: the time is still free.
        Assert.Equal(0, (await Data(await BusySlots(theirs, at.AddHours(-12), at.AddHours(12), otherOwner))).GetArrayLength());
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{TaskId(first)}/accept", new { }, technician));

        // The other owner sees the time as busy, without any detail of whose work it is.
        var slot = (await Data(await BusySlots(theirs, at.AddHours(-12), at.AddHours(12), otherOwner))).EnumerateArray().Single();
        Assert.Equal(at, slot.GetProperty("start").GetDateTime());
        Assert.Equal(at.AddMinutes(150), slot.GetProperty("end").GetDateTime());
        Assert.Equal(2, slot.EnumerateObject().Count());

        // Two hours of work plus 30 minutes of rest: the next appointment starts 2h30 later at the earliest.
        var second = await CreateRequest();
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(second, mine, at.AddHours(1))));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(second, mine, at.AddHours(2))));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(second, mine, at.AddMinutes(-120))));
        await Data(await Assign(second, mine, at.AddMinutes(150)));
    }

    [Fact]
    public async Task AppointmentsStartInWorkingHoursAndOnlyUrgentWorkInTheEvening()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var mine = await AddLinkedTechnician(_owner, email, await factory.TokenAsync(_client, email));
        // UTC + 7 = Vietnam time.
        var normal = await CreateRequest();
        Assert.Equal("SCHEDULE_OUTSIDE_HOURS", await Code(await Assign(normal, mine, InDays(6, -0.5))));   // 06:30
        Assert.Equal("SCHEDULE_OUTSIDE_HOURS", await Code(await Assign(normal, mine, InDays(6, 13))));     // 20:00
        await Data(await Assign(normal, mine, InDays(6, 12.5)));                                          // 19:30

        var urgent = await CreateRequest("Urgent");
        Assert.Equal("SCHEDULE_OUTSIDE_HOURS", await Code(await Assign(urgent, mine, InDays(7, 15))));     // 22:00
        await Data(await Assign(urgent, mine, InDays(7, 14.5)));                                          // 21:30
    }

    [Fact]
    public async Task OfTwoOverlappingTasksOnlyTheFirstAcceptedStands()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        var mine = await AddLinkedTechnician(_owner, email, technician);
        var at = InDays(5, 3);

        // Both bookings are allowed while neither is accepted.
        var firstRequest = await CreateRequest();
        var secondRequest = await CreateRequest();
        var first = TaskId(await Data(await Assign(firstRequest, mine, at)));
        var second = TaskId(await Data(await Assign(secondRequest, mine, at.AddMinutes(30))));
        Assert.False(await OwnerSeesClash(secondRequest));

        await Data(await _client.Post($"/api/v1/maintenance/tasks/{first}/accept", new { }, technician));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await _client.Post($"/api/v1/maintenance/tasks/{second}/accept", new { }, technician)));

        // The owner of the displaced booking is told and sees it marked in the list, the details and the technician's tasks.
        var notices = (await Data(await _client.Get("/api/v1/notifications", _owner))).EnumerateArray()
            .Where(n => n.GetProperty("referenceId").ValueKind == JsonValueKind.String && n.GetProperty("referenceId").GetGuid() == secondRequest)
            .Select(n => n.GetProperty("title").GetString())
            .ToList();
        Assert.Contains("Lịch hẹn bị trùng", notices);
        Assert.True(await OwnerSeesClash(secondRequest));
        Assert.False(await OwnerSeesClash(firstRequest));
        var detail = await Data(await _client.Get($"/api/v1/maintenance/requests/{secondRequest}", _owner));
        Assert.True(detail.GetProperty("currentAssignment").GetProperty("scheduleConflict").GetBoolean());
        var tasks = (await Data(await _client.Get("/api/v1/maintenance/tasks/mine", technician))).EnumerateArray().ToList();
        Assert.True(tasks.Single(t => t.GetProperty("id").GetGuid() == second).GetProperty("scheduleConflict").GetBoolean());
        Assert.False(tasks.Single(t => t.GetProperty("id").GetGuid() == first).GetProperty("scheduleConflict").GetBoolean());

        // Cancelling the displaced booking puts the request back to Pending, without the mark.
        var assignmentId = detail.GetProperty("currentAssignment").GetProperty("id").GetGuid();
        await Data(await _client.Post($"/api/v1/maintenance/assignments/{assignmentId}/cancel", new { reason = "Trùng lịch" }, _owner));
        Assert.False(await OwnerSeesClash(secondRequest));
    }

    /// <summary>
    /// Two tabs pressing "accept" together: the check and the save of one technician run one after the other, so the second
    /// sees the first one's booking (the sequential case is <see cref="OfTwoOverlappingTasksOnlyTheFirstAcceptedStands"/>).
    /// The lock is checked directly: the in-memory test database shares one connection and cannot serve two requests at once.
    /// </summary>
    [Fact]
    public async Task OneTechniciansBookingsAreCheckedOneAtATime()
    {
        var technician = Guid.NewGuid();
        var first = await SmartLiving.Api.Features.Maintenance.TechnicianScheduleService.LockAsync(technician, CancellationToken.None);
        var second = SmartLiving.Api.Features.Maintenance.TechnicianScheduleService.LockAsync(technician, CancellationToken.None);
        await Task.Delay(100);
        Assert.False(second.IsCompleted);

        // Another technician is never held up.
        using (await SmartLiving.Api.Features.Maintenance.TechnicianScheduleService.LockAsync(Guid.NewGuid(), CancellationToken.None))
        {
        }

        first.Dispose();
        (await second.WaitAsync(TimeSpan.FromSeconds(5))).Dispose();
    }

    private async Task<bool> OwnerSeesClash(Guid requestId) =>
        (await Data(await _client.Get("/api/v1/maintenance/requests", _owner))).EnumerateArray()
        .Single(r => r.GetProperty("id").GetGuid() == requestId).GetProperty("scheduleConflict").GetBoolean();

    [Fact]
    public async Task BusySlotsAreOnlyForTheOwnersTechniciansAndAShortRange()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        var mine = await AddLinkedTechnician(_owner, email, technician);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        var from = InDays(1, 0);

        Assert.Equal(HttpStatusCode.NotFound, (await BusySlots(mine, from, from.AddDays(1), otherOwner)).StatusCode);
        Assert.Equal("MSG03", await Code(await BusySlots(mine, from, from.AddDays(40), _owner)));
        Assert.Equal("MSG03", await Code(await BusySlots(mine, from, from.AddDays(-1), _owner)));
    }
}
