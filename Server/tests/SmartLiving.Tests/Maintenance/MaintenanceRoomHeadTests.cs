using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Maintenance;

/// <summary>
/// FE-13: a roommate may report, but the room head (holder of the room's running contract who lives there) answers the cost
/// and it goes on the room head's monthly due. Without a room head the reporter answers and the owner collects directly.
/// </summary>
public sealed class MaintenanceRoomHeadTests(MaintenanceApiFactory factory) : IClassFixture<MaintenanceApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();
    private string _owner = string.Empty;

    public async Task InitializeAsync()
    {
        await factory.SeedAsync();
        _owner = await factory.TokenAsync(_client, MaintenanceApiFactory.OwnerEmail);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Data(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await Body(response);
        Assert.True(expected == response.StatusCode, $"Expected {expected} but got {response.StatusCode}: {body}");
        return body.GetProperty("data");
    }

    private static Guid Id(JsonElement element, string property = "id") => element.GetProperty(property).GetGuid();

    private async Task<JsonElement> Detail(Guid id, string token) => await Data(await _client.Get($"/api/v1/maintenance/requests/{id}", token));

    private async Task<List<string>> NotificationTitles(string token, Guid requestId) =>
        (await Data(await _client.Get("/api/v1/notifications", token))).EnumerateArray()
            .Where(n => n.GetProperty("referenceId").ValueKind == JsonValueKind.String && n.GetProperty("referenceId").GetGuid() == requestId)
            .Select(n => n.GetProperty("title").GetString()!)
            .ToList();

    private async Task WithDb(Func<SmartLivingDbContext, Task> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        await change(db);
        await db.SaveChangesAsync();
    }

    /// <summary>A new room where the head holds an Active contract and a roommate lives without one.</summary>
    private async Task<(string Head, string Roommate, Guid HeadOccupancy, Guid Contract)> RoomWithRoommate()
    {
        var headEmail = await factory.CreateUserAsync(UserRoles.Resident);
        var roommateEmail = await factory.CreateUserAsync(UserRoles.Resident);
        var headOccupancy = Guid.NewGuid();
        var contract = Guid.NewGuid();
        await WithDb(async db =>
        {
            var now = DateTime.UtcNow;
            var today = VietnamTime.DateOf(now);
            var owner = DatabaseInitializer.DemoIds.Owner;
            var room = new Room(Guid.NewGuid(), MaintenanceApiFactory.MiniHouseId, $"R{Guid.NewGuid():N}"[..6], 2, 25, 3_000_000, 3, now);
            db.Rooms.Add(room);
            var people = new List<Resident>();
            foreach (var email in new[] { headEmail, roommateEmail })
            {
                var user = await db.Users.SingleAsync(u => u.Email == email);
                people.Add(new Resident(Guid.NewGuid(), owner, user.Id, email == headEmail ? "Trưởng Phòng" : "Bạn Ở Ghép",
                    $"0{Random.Shared.NextInt64(10_000_000_000, 99_999_999_999)}", null, email, null, now));
            }
            db.Residents.AddRange(people);
            foreach (var (resident, id, head) in new[] { (people[0], headOccupancy, true), (people[1], Guid.NewGuid(), false) })
            {
                var occupancy = new Occupancy(id, room.Id, resident.Id, today.AddDays(-30), head, now);
                db.Occupancies.Add(occupancy);
                db.Entry(occupancy).Property(o => o.Status).CurrentValue = OccupancyStatus.Active;
            }
            db.Add(new RentalContract(contract, $"HD-{Guid.NewGuid():N}"[..20], MaintenanceApiFactory.MiniHouseId, room.Id, people[0].Id,
                today.AddMonths(-1), today.AddMonths(11), 3_000_000, 0, 5, owner, now, status: ContractStatus.Active));
        });
        return (await factory.TokenAsync(_client, headEmail), await factory.TokenAsync(_client, roommateEmail), headOccupancy, contract);
    }

    /// <summary>Reported by <paramref name="reporter"/>, quoted 250.000 đ and approved for the residents to pay.</summary>
    private async Task<(Guid RequestId, Guid TaskId, Guid QuoteId, string Technician)> QuotedForResidents(string reporter)
    {
        var requestId = Id(await Data(await _client.PostForm("/api/v1/maintenance/requests", reporter, new Dictionary<string, string?>
        {
            ["category"] = "AirConditioner", ["title"] = "Máy lạnh chảy nước", ["description"] = "Chảy nước nhiều.", ["priority"] = "Medium",
        }, 1), HttpStatusCode.Created));
        var email = await factory.CreateUserAsync(UserRoles.Technician);
        var technician = await factory.TokenAsync(_client, email);
        await Data(await _client.Post("/api/v1/technicians", new { email }, _owner), HttpStatusCode.Created);
        var invitation = (await Data(await _client.Get("/api/v1/technician-invitations/mine", technician))).EnumerateArray().First();
        var technicianId = (await Data(await _client.Post($"/api/v1/technician-invitations/{Id(invitation)}/accept",
            new { phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), specialty = "Electrical" }, technician))).GetProperty("technicianId").GetGuid();
        var taskId = Id((await Data(await _client.Post($"/api/v1/maintenance/requests/{requestId}/assign",
            new { technicianId, quoteRequired = true }, _owner))).GetProperty("currentAssignment"), "taskId");
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/accept", new { durationMinutes = 120 }, technician));
        await Data(await _client.Post($"/api/v1/maintenance/tasks/{taskId}/quote",
            new { materialCost = 150000, laborCost = 100000, note = "Thay ống thoát nước." }, technician));
        var quoteId = Id((await Detail(requestId, _owner)).GetProperty("quotes").EnumerateArray().Last());
        await Data(await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/decision", new { decision = "Approve", costParty = "Resident" }, _owner));
        return (requestId, taskId, quoteId, technician);
    }

    private Task<HttpResponseMessage> AnswerQuote(Guid quoteId, string token) =>
        _client.Post($"/api/v1/maintenance/quotes/{quoteId}/resident-response", new { decision = "Agree", residentShare = 250000 }, token);

    /// <summary>The list row waits for a resident's answer; true when it is the caller who answers.</summary>
    private async Task<bool> AsksInList(Guid requestId, string token)
    {
        var row = (await Data(await _client.Get("/api/v1/maintenance/requests", token))).EnumerateArray().Single(r => Id(r) == requestId);
        Assert.Equal("WaitingResident", row.GetProperty("costConsent").GetString());
        return row.GetProperty("canAnswerCost").GetBoolean();
    }

    /// <summary>Who the owner's list says owes the open share.</summary>
    private async Task<string?> Debtor(Guid requestId, string token) =>
        (await Data(await _client.Get("/api/v1/maintenance/requests", token))).EnumerateArray().Single(r => Id(r) == requestId)
            .GetProperty("shareDebtorName").GetString();

    private async Task<bool> InMyHistory(Guid requestId, string token) =>
        (await Data(await _client.Get("/api/v1/maintenance/history/mine", token))).EnumerateArray().Any(r => Id(r) == requestId);

    private async Task<decimal> Charged(Guid contract)
    {
        using var scope = factory.Services.CreateScope();
        var charges = scope.ServiceProvider.GetRequiredService<IMaintenanceChargeRepository>();
        return (await charges.PendingTotalsAsync([contract], CancellationToken.None)).GetValueOrDefault(contract);
    }

    /// <summary>The technician repairs and the owner assesses the approved 250.000 đ to the residents.</summary>
    private async Task<JsonElement> RepairAndAssess(Guid requestId, Guid taskId, string technician)
    {
        await Complete(taskId, technician);
        return await Assess(requestId);
    }

    private async Task Complete(Guid taskId, string technician) =>
        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician,
            new Dictionary<string, string?> { ["outcome"] = "Success", ["result"] = "Đã thay ống." }, 1));

    private async Task<JsonElement> Assess(Guid requestId) =>
        await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/assessment", new { costParty = "Resident" }, _owner));

    private Task ReportedDaysAgo(Guid requestId, int days) => WithDb(async db =>
    {
        var request = await db.MaintenanceRequests.SingleAsync(r => r.Id == requestId);
        db.Entry(request).Property(r => r.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-days);
    });

    /// <summary>The room head moves out and the contract ends; the roommate leaves too when <paramref name="everybody"/>.</summary>
    private Task HeadLeaves(Guid headOccupancy, Guid contract, bool everybody) => WithDb(async db =>
    {
        var now = DateTime.UtcNow;
        var roomId = (await db.Occupancies.SingleAsync(o => o.Id == headOccupancy)).RoomId;
        foreach (var stay in await db.Occupancies.Where(o => o.RoomId == roomId && (everybody || o.Id == headOccupancy)).ToListAsync())
        {
            stay.CheckOut(VietnamTime.DateOf(now), now);
        }
        db.Entry(await db.Set<RentalContract>().SingleAsync(c => c.Id == contract)).Property(c => c.Status).CurrentValue = ContractStatus.Terminated;
    });

    /// <summary>A new Active contract in the room: for <paramref name="email"/>'s resident, who checks in today when new.</summary>
    private async Task<Guid> SignContract(Guid requestId, string email, bool checkIn)
    {
        var contract = Guid.NewGuid();
        await WithDb(async db =>
        {
            var now = DateTime.UtcNow;
            var today = VietnamTime.DateOf(now);
            var owner = DatabaseInitializer.DemoIds.Owner;
            var roomId = (await db.MaintenanceRequests.SingleAsync(r => r.Id == requestId)).RoomId;
            var user = await db.Users.SingleAsync(u => u.Email == email);
            var resident = await db.Residents.FirstOrDefaultAsync(r => r.UserId == user.Id);
            if (resident is null)
            {
                resident = new Resident(Guid.NewGuid(), owner, user.Id, "Khách Mới",
                    $"0{Random.Shared.NextInt64(10_000_000_000, 99_999_999_999)}", null, email, null, now);
                db.Residents.Add(resident);
            }
            if (checkIn)
            {
                var stay = new Occupancy(Guid.NewGuid(), roomId, resident.Id, today, true, now);
                db.Occupancies.Add(stay);
                db.Entry(stay).Property(o => o.Status).CurrentValue = OccupancyStatus.Active;
            }
            db.Add(new RentalContract(contract, $"HD-{Guid.NewGuid():N}"[..20], MaintenanceApiFactory.MiniHouseId, roomId, resident.Id,
                today, today.AddMonths(12), 3_000_000, 0, 5, owner, now, status: ContractStatus.Active));
        });
        return contract;
    }

    private async Task<string> EmailOf(string token) =>
        (await Data(await _client.Get("/api/v1/auth/me", token))).GetProperty("email").GetString()!;

    [Fact]
    public async Task ANewTenantNeitherSeesNorPaysForAnOlderRequest()
    {
        var (head, roommate, headOccupancy, contract) = await RoomWithRoommate();
        var (requestId, taskId, quoteId, technician) = await QuotedForResidents(roommate);
        await ReportedDaysAgo(requestId, 5);
        await Data(await AnswerQuote(quoteId, head));
        await HeadLeaves(headOccupancy, contract, everybody: true);
        var email = await factory.CreateUserAsync(UserRoles.Resident);
        var newContract = await SignContract(requestId, email, checkIn: true);
        var tenant = await factory.TokenAsync(_client, email);

        Assert.DoesNotContain((await Data(await _client.Get("/api/v1/maintenance/requests", tenant))).EnumerateArray(), r => Id(r) == requestId);
        Assert.False(await InMyHistory(requestId, tenant));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/maintenance/requests/{requestId}", tenant)).StatusCode);

        // The earlier room head agreed, so the owner collects from them directly and nobody's bill gets the amount.
        var assessed = await RepairAndAssess(requestId, taskId, technician);
        Assert.Equal("Closed", assessed.GetProperty("status").GetString());
        Assert.Equal("Pending", assessed.GetProperty("assessment").GetProperty("shareStatus").GetString());
        Assert.Equal(0m, await Charged(newContract));
        Assert.Equal(0m, await Charged(contract));
        Assert.Contains("Chi phí sửa chữa bạn chịu", await NotificationTitles(head, requestId));
        Assert.DoesNotContain("Chi phí sửa chữa bạn chịu", await NotificationTitles(roommate, requestId));

        await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/resident-share", new { outcome = "Collected" }, _owner));
        Assert.Contains("Chủ nhà đã xác nhận thu tiền sửa chữa", await NotificationTitles(head, requestId));
    }

    [Theory]
    [InlineData(false)]    // the roommate stays and signs the new contract
    [InlineData(true)]     // a new tenant moves in on the day of the report, which the check-in date cannot tell apart
    public async Task ANewContractHolderIsAskedBeforeTheyAreCharged(bool newTenant)
    {
        var (head, roommate, headOccupancy, contract) = await RoomWithRoommate();
        var (requestId, taskId, quoteId, technician) = await QuotedForResidents(roommate);
        await Data(await AnswerQuote(quoteId, head));
        await HeadLeaves(headOccupancy, contract, everybody: newTenant);
        var email = newTenant ? await factory.CreateUserAsync(UserRoles.Resident) : await EmailOf(roommate);
        var newContract = await SignContract(requestId, email, checkIn: newTenant);
        var holder = await factory.TokenAsync(_client, email);
        var name = newTenant ? "Khách Mới" : "Bạn Ở Ghép";

        await Complete(taskId, technician);
        var beforeAssessing = await Detail(requestId, _owner);
        Assert.True(beforeAssessing.GetProperty("costPayerChanged").GetBoolean());
        Assert.Equal(name, beforeAssessing.GetProperty("costPayerName").GetString());
        var assessed = await Assess(requestId);
        Assert.Equal("Awaiting", assessed.GetProperty("assessment").GetProperty("shareStatus").GetString());
        Assert.Equal(0m, await Charged(newContract));
        Assert.True(await AsksInList(requestId, holder));
        Assert.Null(await Debtor(requestId, _owner));

        await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/assessment/resident-response",
            new { decision = "Agree", residentShare = 250000 }, holder));
        Assert.Equal(250000m, await Charged(newContract));
        Assert.Equal(name, await Debtor(requestId, _owner));
    }

    [Fact]
    public async Task WhenTheHeadLeavesAndNobodySignsTheAgreedShareIsCollectedDirectly()
    {
        var (head, roommate, headOccupancy, contract) = await RoomWithRoommate();
        var (requestId, taskId, quoteId, technician) = await QuotedForResidents(roommate);
        await Data(await AnswerQuote(quoteId, head));
        await HeadLeaves(headOccupancy, contract, everybody: false);

        var assessed = await RepairAndAssess(requestId, taskId, technician);
        Assert.Equal("Pending", assessed.GetProperty("assessment").GetProperty("shareStatus").GetString());
        Assert.Equal(0m, await Charged(contract));
        Assert.Contains("Chi phí sửa chữa bạn chịu", await NotificationTitles(head, requestId));
        // The roommate reported it, but the one who agreed owes it.
        Assert.Equal("Trưởng Phòng", await Debtor(requestId, _owner));
        Assert.Null(await Debtor(requestId, roommate));
        Assert.False((await Detail(requestId, _owner)).GetProperty("costPayerChanged").GetBoolean());
    }

    [Fact]
    public async Task ARenewalKeepsTheAgreementOfTheRoomHead()
    {
        var (head, roommate, _, contract) = await RoomWithRoommate();
        var (requestId, taskId, quoteId, technician) = await QuotedForResidents(roommate);
        await Data(await AnswerQuote(quoteId, head));
        await WithDb(async db => db.Entry(await db.Set<RentalContract>().SingleAsync(c => c.Id == contract))
            .Property(c => c.Status).CurrentValue = ContractStatus.Renewed);
        var renewal = await SignContract(requestId, await EmailOf(head), checkIn: false);

        var assessed = await RepairAndAssess(requestId, taskId, technician);
        Assert.Equal("Closed", assessed.GetProperty("status").GetString());
        Assert.Equal(250000m, await Charged(renewal));
        // Both the reporter and the room head who pays find the closed record in their own history.
        Assert.True(await InMyHistory(requestId, roommate));
        Assert.True(await InMyHistory(requestId, head));
        Assert.Equal("Trưởng Phòng", await Debtor(requestId, _owner));
        Assert.False((await Detail(requestId, _owner)).GetProperty("costPayerChanged").GetBoolean());
    }

    [Fact]
    public async Task TheRoomHeadAnswersAndPaysForARoommatesRepair()
    {
        var (head, roommate, _, contract) = await RoomWithRoommate();
        var (requestId, taskId, quoteId, technician) = await QuotedForResidents(roommate);

        // The roommate sees who is asked but cannot agree for the room head; only the room head is asked.
        Assert.False(await AsksInList(requestId, roommate));
        Assert.True(await AsksInList(requestId, head));
        var seenByRoommate = await Detail(requestId, roommate);
        Assert.False(seenByRoommate.GetProperty("canAnswerCost").GetBoolean());
        Assert.Equal("Trưởng Phòng", seenByRoommate.GetProperty("costPayerName").GetString());
        var refused = await _client.Post($"/api/v1/maintenance/quotes/{quoteId}/resident-response", new { decision = "Agree", residentShare = 250000 }, roommate);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("NOT_ROOM_PAYER", (await Body(refused)).GetProperty("code").GetString());
        Assert.Contains("Xác nhận chi phí sửa chữa", await NotificationTitles(head, requestId));
        Assert.DoesNotContain("Xác nhận chi phí sửa chữa", await NotificationTitles(roommate, requestId));

        // The room head finds the roommate's request in their list, cannot edit it, and agrees.
        Assert.Contains((await Data(await _client.Get("/api/v1/maintenance/requests", head))).EnumerateArray(), r => Id(r) == requestId);
        var seenByHead = await Detail(requestId, head);
        Assert.True(seenByHead.GetProperty("canAnswerCost").GetBoolean());
        Assert.False(seenByHead.GetProperty("canEdit").GetBoolean());
        await Data(await AnswerQuote(quoteId, head));

        // Repaired and assessed at the agreed amount: the share waits for the room head's next monthly due.
        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/progress", technician,
            new Dictionary<string, string?> { ["note"] = "Bắt đầu sửa." }, 0));
        await Data(await _client.PostForm($"/api/v1/maintenance/tasks/{taskId}/complete", technician,
            new Dictionary<string, string?> { ["outcome"] = "Success", ["result"] = "Đã thay ống." }, 1));
        await Data(await _client.Post($"/api/v1/maintenance/history/{requestId}/assessment",
            new { costParty = "Resident", note = "Ống gãy do va đập." }, _owner));
        Assert.Contains("Chi phí sửa chữa bạn chịu", await NotificationTitles(head, requestId));
        using var scope = factory.Services.CreateScope();
        var charges = scope.ServiceProvider.GetRequiredService<IMaintenanceChargeRepository>();
        Assert.Equal(250000m, (await charges.PendingTotalsAsync([contract], CancellationToken.None))[contract]);
    }

    [Fact]
    public async Task WithoutARoomHeadTheReporterAnswersAndPaysTheOwnerDirectly()
    {
        var (head, roommate, headOccupancy, contract) = await RoomWithRoommate();
        var (requestId, _, quoteId, _) = await QuotedForResidents(roommate);

        // The room head checks out: the contract still names them, but nobody heads the room any more.
        await WithDb(async db =>
        {
            var occupancy = await db.Occupancies.SingleAsync(o => o.Id == headOccupancy);
            occupancy.CheckOut(VietnamTime.DateOf(DateTime.UtcNow), DateTime.UtcNow);
        });
        Assert.True(await AsksInList(requestId, roommate));
        var seen = await Detail(requestId, roommate);
        Assert.True(seen.GetProperty("canAnswerCost").GetBoolean());
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("costPayerName").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.Get($"/api/v1/maintenance/requests/{requestId}", head)).StatusCode);
        await Data(await AnswerQuote(quoteId, roommate));

        using var scope = factory.Services.CreateScope();
        var charges = scope.ServiceProvider.GetRequiredService<IMaintenanceChargeRepository>();
        Assert.False((await charges.PendingTotalsAsync([contract], CancellationToken.None)).ContainsKey(contract));
    }
}
