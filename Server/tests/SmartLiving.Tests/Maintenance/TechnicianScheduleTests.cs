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
/// One technician login works for several owners: work they accepted with one owner locks the time they said it takes for
/// all of them.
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
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{TaskId(first)}/accept", new { durationMinutes = 120 }, technician));

        // The other owner sees the time as busy, without any detail of whose work it is.
        var slot = (await Data(await BusySlots(theirs, at.AddHours(-12), at.AddHours(12), otherOwner))).EnumerateArray().Single();
        Assert.Equal(at, slot.GetProperty("start").GetDateTime());
        Assert.Equal(at.AddMinutes(150), slot.GetProperty("end").GetDateTime());
        Assert.Equal(2, slot.EnumerateObject().Count());

        // Two hours of work plus 30 minutes of rest: the next appointment starts 2h30 later at the earliest. Before it, the
        // shortest visit (30 + 30 minutes) has to fit.
        var second = await CreateRequest();
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(second, mine, at.AddHours(1))));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(second, mine, at.AddHours(2))));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(second, mine, at.AddMinutes(-30))));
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

        await Data(await _client.Post($"/api/v1/maintenance/tasks/{first}/accept", new { durationMinutes = 120 }, technician));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await _client.Post($"/api/v1/maintenance/tasks/{second}/accept", new { durationMinutes = 120 }, technician)));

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

    private Task<HttpResponseMessage> Accept(Guid taskId, string token, int? durationMinutes) =>
        _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes }, token);

    private async Task<(string Technician, Guid Entry)> NewTechnician()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        return (technician, await AddLinkedTechnician(_owner, email, technician));
    }

    [Fact]
    public async Task AcceptingNeedsAWorkingTimeFrom30MinutesTo8Hours()
    {
        var (technician, mine) = await NewTechnician();
        var requestId = await CreateRequest();
        var assigned = await Data(await Assign(requestId, mine, InDays(9, 2)));
        Assert.Equal(JsonValueKind.Null, assigned.GetProperty("currentAssignment").GetProperty("durationMinutes").ValueKind);
        var task = TaskId(assigned);

        var missing = await Body(await Accept(task, technician, null));
        Assert.Equal("MSG02", missing.GetProperty("code").GetString());
        Assert.Equal("durationMinutes", missing.GetProperty("field").GetString());
        foreach (var wrong in new[] { -60, 0, 29, 481 })
        {
            Assert.Equal("MSG03", await Code(await Accept(task, technician, wrong)));
        }
        // Nothing was accepted by the refused calls, and both limits are inside the range.
        Assert.Equal(30, (await Data(await Accept(task, technician, 30))).GetProperty("durationMinutes").GetInt32());
        var longest = TaskId(await Data(await Assign(await CreateRequest(), mine, InDays(10, 2))));
        await Data(await Accept(longest, technician, 480));

        var seen = await Data(await _client.Get($"/api/v1/maintenance/requests/{requestId}", _owner));
        Assert.Equal(30, seen.GetProperty("currentAssignment").GetProperty("durationMinutes").GetInt32());
    }

    [Theory]
    [InlineData(30)]
    [InlineData(240)]
    [InlineData(480)]
    public async Task AcceptedWorkBlocksItsOwnLengthPlusTheRest(int minutes)
    {
        var (technician, mine) = await NewTechnician();
        var at = InDays(12, 2);
        await Data(await Accept(TaskId(await Data(await Assign(await CreateRequest(), mine, at))), technician, minutes));

        var free = at.AddMinutes(minutes + 30);
        var slot = (await Data(await BusySlots(mine, at.AddHours(-1), at.AddHours(12), _owner))).EnumerateArray().Single();
        Assert.Equal(free, slot.GetProperty("end").GetDateTime());
        // Seen from a range that starts long after the appointment: still busy until the rest ends.
        Assert.Equal(1, (await Data(await BusySlots(mine, free.AddMinutes(-5), free.AddHours(3), _owner))).GetArrayLength());
        Assert.Equal(0, (await Data(await BusySlots(mine, free, free.AddHours(3), _owner))).GetArrayLength());

        var next = await CreateRequest();
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Assign(next, mine, free.AddMinutes(-5))));
        await Data(await Assign(next, mine, free));
    }

    private Task<HttpResponseMessage> Reschedule(JsonElement detail, DateTime? scheduledAt, string? token = null) =>
        _client.Post($"/api/v1/maintenance/assignments/{detail.GetProperty("currentAssignment").GetProperty("id").GetGuid()}/reschedule",
            new { scheduledAt }, token ?? _owner);

    [Fact]
    public async Task OwnerMovesAnAcceptedAppointmentWithoutLosingTheTechnician()
    {
        var (technician, mine) = await NewTechnician();
        var at = InDays(17, 2);
        var requestId = await CreateRequest();
        var assigned = await Data(await Assign(requestId, mine, at));
        var task = TaskId(assigned);
        await Data(await Accept(task, technician, 120));
        // Another accepted job three hours after the first one.
        await Data(await Accept(TaskId(await Data(await Assign(await CreateRequest(), mine, at.AddHours(3)))), technician, 60));

        Assert.Equal("MSG02", await Code(await Reschedule(assigned, null)));
        Assert.Equal("MSG03", await Code(await Reschedule(assigned, DateTime.UtcNow.AddHours(-1))));
        Assert.Equal("MSG03", await Code(await Reschedule(assigned, at)));
        Assert.Equal("SCHEDULE_OUTSIDE_HOURS", await Code(await Reschedule(assigned, InDays(18, 18))));
        Assert.Equal(HttpStatusCode.Forbidden, (await Reschedule(assigned, at.AddDays(1), technician)).StatusCode);
        // Its two hours and the rest would reach the other job; moving inside its own old time is fine.
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", await Code(await Reschedule(assigned, at.AddHours(1))));
        await Data(await Reschedule(assigned, at.AddMinutes(30)));

        var moved = await Data(await Reschedule(assigned, at.AddDays(1)));
        var current = moved.GetProperty("currentAssignment");
        Assert.Equal(at.AddDays(1), current.GetProperty("scheduledAt").GetDateTime());
        Assert.Equal(120, current.GetProperty("durationMinutes").GetInt32());
        Assert.Equal(task, TaskId(moved));
        Assert.Equal("Accepted", moved.GetProperty("status").GetString());
        Assert.Equal("Rescheduled", moved.GetProperty("timeline").EnumerateArray().Last().GetProperty("action").GetString());
        // The old time is free again.
        Assert.Equal(0, (await Data(await BusySlots(mine, at, at.AddHours(2), _owner))).GetArrayLength());

        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{task}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Đang sửa." }, 0));
        Assert.Equal("INVALID_STATUS", await Code(await Reschedule(assigned, at.AddDays(2))));
    }

    [Fact]
    public async Task WorkThatReachesTheNextJobIsRefusedUntilItIsShortEnough()
    {
        var (technician, mine) = await NewTechnician();
        var at = InDays(13, 2);      // 09:00 Vietnam time
        // Both are booked before either is accepted; the later one is accepted first.
        var early = TaskId(await Data(await Assign(await CreateRequest(), mine, at)));
        var late = TaskId(await Data(await Assign(await CreateRequest(), mine, at.AddHours(3))));
        await Data(await Accept(late, technician, 60));

        var refused = await Body(await Accept(early, technician, 151));
        Assert.Equal("TECHNICIAN_TIME_CONFLICT", refused.GetProperty("code").GetString());
        Assert.Equal("durationMinutes", refused.GetProperty("field").GetString());
        Assert.Contains("12:00", refused.GetProperty("message").GetString());
        Assert.Contains("13:00", refused.GetProperty("message").GetString());
        // 2h30 of work and 30 minutes of rest end exactly when the next job starts.
        await Data(await Accept(early, technician, 150));
    }

    [Fact]
    public async Task WorkThatReachesABusyTimeIsRefused()
    {
        var (technician, mine) = await NewTechnician();
        var at = InDays(14, 2);
        var task = TaskId(await Data(await Assign(await CreateRequest(), mine, at)));
        await Data(await AddBusy(technician, at.AddHours(2), at.AddHours(4)), HttpStatusCode.Created);

        Assert.Equal("TECHNICIAN_BUSY", await Code(await Accept(task, technician, 120)));
        await Data(await Accept(task, technician, 90));
    }

    [Fact]
    public async Task LongWorkMarksLaterBookingsAndShortWorkDoesNot()
    {
        var (technician, mine) = await NewTechnician();
        var at = InDays(15, 2);
        var first = TaskId(await Data(await Assign(await CreateRequest(), mine, at)));
        var later = await CreateRequest();
        await Data(await Assign(later, mine, at.AddHours(4)));
        await Data(await Accept(first, technician, 240));
        Assert.True(await OwnerSeesClash(later));

        var shortWork = TaskId(await Data(await Assign(await CreateRequest(), mine, InDays(16, 2))));
        var soon = await CreateRequest();
        await Data(await Assign(soon, mine, InDays(16, 3)));
        await Data(await Accept(shortWork, technician, 30));
        Assert.False(await OwnerSeesClash(soon));
    }

    /// <summary>Work accepted before the technician had to give its length (demo data, V39) counts as two hours.</summary>
    [Fact]
    public async Task OlderAcceptedWorkWithoutALengthCountsAsTwoHours()
    {
        var (technician, mine) = await NewTechnician();
        var at = InDays(17, 2);
        var assigned = await Data(await Assign(await CreateRequest(), mine, at));
        await Data(await Accept(TaskId(assigned), technician, 480));
        var assignmentId = assigned.GetProperty("currentAssignment").GetProperty("id").GetGuid();
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>().MaintenanceAssignments
                .Where(a => a.Id == assignmentId)
                .ExecuteUpdateAsync(a => a.SetProperty(x => x.DurationMinutes, (int?)null));
        }

        var slot = (await Data(await BusySlots(mine, at.AddHours(-1), at.AddHours(12), _owner))).EnumerateArray().Single();
        Assert.Equal(at.AddMinutes(150), slot.GetProperty("end").GetDateTime());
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

    private Task<HttpResponseMessage> AddBusy(string token, DateTime start, DateTime end, string? note = null) =>
        _client.Post("/api/v1/maintenance/technicians/me/busy-times", new { start, end, note }, token);

    [Fact]
    public async Task ABusyTimeBlocksEveryOwnerWithoutItsNote()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        var otherOwner = await factory.TokenAsync(_client, MaintenanceApiFactory.OtherOwnerEmail);
        var mine = await AddLinkedTechnician(_owner, email, technician);
        var theirs = await AddLinkedTechnician(otherOwner, email, technician);
        var start = InDays(4, 6);      // 13:00 Vietnam time
        var added = await Data(await AddBusy(technician, start, start.AddHours(4), "Khám bệnh"), HttpStatusCode.Created);

        // Both owners see the time as busy, without the reason.
        foreach (var (entry, owner) in new[] { (mine, _owner), (theirs, otherOwner) })
        {
            var slot = (await Data(await BusySlots(entry, start.AddHours(-6), start.AddHours(6), owner))).EnumerateArray().Single();
            Assert.Equal(start, slot.GetProperty("start").GetDateTime());
            Assert.Equal(start.AddHours(4), slot.GetProperty("end").GetDateTime());
            Assert.Equal(2, slot.EnumerateObject().Count());
        }

        // Inside, or too close before it: refused, also for urgent work. Just before and just after: allowed.
        var request = await CreateRequest("Urgent");
        Assert.Equal("TECHNICIAN_BUSY", await Code(await Assign(request, mine, start.AddHours(1))));
        Assert.Equal("TECHNICIAN_BUSY", await Code(await Assign(request, mine, start.AddMinutes(-30))));
        await Data(await Assign(request, mine, start.AddMinutes(-60)));
        await Data(await Assign(await CreateRequest(), mine, start.AddHours(4)));

        // Only the technician who entered it can list or remove it; then the time is free again.
        var other = await factory.TokenAsync(_client, await factory.CreateUserAsync(UserRoles.Technician));
        Assert.Equal(0, (await Data(await _client.Get("/api/v1/maintenance/technicians/me/busy-times", other))).GetArrayLength());
        var id = added.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await Remove(id, other)).StatusCode);
        Assert.Equal("Khám bệnh", (await Data(await _client.Get("/api/v1/maintenance/technicians/me/busy-times", technician)))
            .EnumerateArray().Single().GetProperty("note").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Remove(id, technician)).StatusCode);
        await Data(await Assign(await CreateRequest(), mine, start.AddHours(1)));
        Assert.Equal(HttpStatusCode.Forbidden, (await AddBusy(_owner, start, start.AddHours(1))).StatusCode);
    }

    [Fact]
    public async Task ABusyTimeRespectsAcceptedWorkAndMarksWaitingWork()
    {
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        var mine = await AddLinkedTechnician(_owner, email, technician);
        var at = InDays(8, 3);
        var acceptedTask = TaskId(await Data(await Assign(await CreateRequest(), mine, at)));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{acceptedTask}/accept", new { durationMinutes = 120 }, technician));
        var waiting = await CreateRequest();
        var waitingTask = TaskId(await Data(await Assign(waiting, mine, at.AddHours(5))));

        Assert.Equal("BUSY_TIME_HAS_APPOINTMENT", await Code(await AddBusy(technician, at.AddHours(1), at.AddHours(9))));
        var busy = await Data(await AddBusy(technician, at.AddMinutes(150), at.AddHours(9)), HttpStatusCode.Created);
        Assert.Equal("BUSY_TIME_OVERLAP", await Code(await AddBusy(technician, at.AddHours(8), at.AddHours(10))));

        // The waiting booking is marked, its owner is told, and it can only be accepted once the time is free again.
        Assert.True(await OwnerSeesClash(waiting));
        Assert.Contains((await Data(await _client.Get("/api/v1/notifications", _owner))).EnumerateArray(),
            n => n.GetProperty("referenceId").ToString() == waiting.ToString() && n.GetProperty("title").GetString() == "Lịch hẹn bị trùng");
        Assert.Equal("TECHNICIAN_BUSY", await Code(await _client.Post($"/api/v1/maintenance/tasks/{waitingTask}/accept", new { durationMinutes = 120 }, technician)));
        await Remove(busy.GetProperty("id").GetGuid(), technician);
        Assert.False(await OwnerSeesClash(waiting));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{waitingTask}/accept", new { durationMinutes = 120 }, technician));
    }

    [Fact]
    public async Task ABusyTimeNeedsAValidRange()
    {
        var technician = await factory.TokenAsync(_client, await factory.CreateUserAsync(UserRoles.Technician));
        var start = InDays(2, 3);
        Assert.Equal("MSG02", await Code(await _client.Post("/api/v1/maintenance/technicians/me/busy-times", new { start }, technician)));
        Assert.Equal("MSG03", await Code(await AddBusy(technician, start, start.AddHours(-1))));
        Assert.Equal("MSG03", await Code(await AddBusy(technician, start, start.AddMinutes(10))));
        Assert.Equal("MSG03", await Code(await AddBusy(technician, start, start.AddDays(32))));
        Assert.Equal("MSG03", await Code(await AddBusy(technician, InDays(-3, 0), InDays(-2, 0))));
        Assert.Equal("MSG03", await Code(await AddBusy(technician, InDays(200, 0), InDays(201, 0))));
        // A whole day that has already begun is fine.
        await Data(await AddBusy(technician, DateTime.UtcNow.AddHours(-3), DateTime.UtcNow.AddHours(21)), HttpStatusCode.Created);
    }

    private async Task<HttpResponseMessage> Remove(Guid id, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/maintenance/technicians/me/busy-times/{id}");
        request.Headers.Authorization = new("Bearer", token);
        return await _client.SendAsync(request);
    }
}
