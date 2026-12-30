using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.Contracts;

/// <summary>
/// FE-22: which days a contract may cover and what may still be renewed or activated (BR-12, BR-19, BR-47, BR-48), and
/// what is settled when it ends.
/// </summary>
public sealed class ContractPeriodRulesTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    private static readonly Guid Owner = DatabaseInitializer.DemoIds.Owner;

    private readonly HttpClient _client = factory.CreateClient();

    private sealed record Place(Guid House, Guid Room, Guid Holder, Guid Contract);

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<JsonElement> Refused(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var body = await Body(response);
        Assert.Equal((status, code), (response.StatusCode, body.GetProperty("code").GetString()));
        return body;
    }

    private static async Task<JsonElement> Done(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await Body(response)).GetProperty("data");
    }

    private async Task<string> Login() =>
        (await Done(await _client.Post("/api/v1/auth/login", new { email = "demo@smartliving.local", password = DatabaseInitializer.DemoPassword })))
            .GetProperty("accessToken").GetString()!;

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private static Resident Person() => new(Guid.NewGuid(), Owner, null, $"Cư dân {Guid.NewGuid():N}", Guid.NewGuid().ToString("N")[..12],
        "0901234567", null, null, DateTime.UtcNow);

    /// <summary>A room under a contract. <paramref name="leftOn"/>: the holder lived there and left on that day.</summary>
    private Task<Place> Room(DateOnly start, DateOnly end, string status = ContractStatus.Active, DateOnly? leftOn = null) => Db(async db =>
    {
        var now = DateTime.UtcNow;
        var house = new MiniHouse(Guid.NewGuid(), Owner, $"Nhà trọ {Guid.NewGuid():N}", "Test address", null, null, null, null, null, now);
        var room = new Room(Guid.NewGuid(), house.Id, "P1", 1, 20m, 3_000_000m, 4, now);
        var holder = Person();
        var contract = new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], house.Id, room.Id, holder.Id, start, end,
            3_000_000m, 2_000_000m, 5, Owner, now, status: status);
        db.AddRange(house, room, holder, contract);
        if (leftOn is { } left)
        {
            var stay = new Occupancy(Guid.NewGuid(), room.Id, holder.Id, start, true, null, null, OccupancyStatus.Active, now);
            stay.CheckOut(left, now);
            db.Add(stay);
        }
        await db.SaveChangesAsync();
        return new Place(house.Id, room.Id, holder.Id, contract.Id);
    });

    private Task<Guid> Newcomer() => Db(async db =>
    {
        var resident = Person();
        db.Add(resident);
        await db.SaveChangesAsync();
        return resident.Id;
    });

    private Task<HttpResponseMessage> Draft(string token, Guid room, Guid resident, DateOnly start) =>
        _client.Post("/api/v1/contracts", new { roomId = room, residentId = resident, startDate = Iso(start), endDate = Iso(Today.AddYears(1)),
            monthlyRent = 3_000_000m, depositAmount = 2_000_000m, paymentDueDay = 5 }, token);

    private Task<HttpResponseMessage> Activate(string token, Guid contract) =>
        _client.Post($"/api/v1/contracts/{contract}/activate", new { depositAmount = 2_000_000m, depositReceivedOn = Iso(Today), paymentMethod = "Cash" }, token);

    private Task<HttpResponseMessage> Renew(string token, Guid contract, DateOnly end) =>
        _client.Post($"/api/v1/contracts/{contract}/renew", new { newEndDate = Iso(end) }, token);

    private Task<HttpResponseMessage> Terminate(string token, Guid contract, decimal? refunded = null) =>
        _client.Post($"/api/v1/contracts/{contract}/terminate", new { reason = "Trả phòng", depositRefunded = refunded }, token);

    private async Task<string> Status(string token, Guid contract) =>
        (await Done(await _client.Get($"/api/v1/contracts/{contract}", token))).GetProperty("status").GetString()!;

    [Fact]
    public async Task DaysChargedToTheLastTenantAreNotChargedAgain()
    {
        var token = await Login();
        var leftOn = Today.AddDays(-5);
        var place = await Room(Today.AddMonths(-3), Today.AddMonths(6), leftOn: leftOn);
        await Done(await Terminate(token, place.Contract));
        var next = await Newcomer();

        var refused = await Refused(await Draft(token, place.Room, next, leftOn.AddDays(-1)), HttpStatusCode.Conflict, "CONTRACT_OVERLAP");
        Assert.Equal("startDate", refused.GetProperty("field").GetString());
        // One leaves in the morning, the other arrives in the afternoon.
        await Done(await Draft(token, place.Room, next, leftOn));
    }

    [Fact]
    public async Task AnExpiredContractKeepsItsDaysButAnUnusedOneDoesNot()
    {
        var token = await Login();
        var next = await Newcomer();
        var expired = await Room(Today.AddYears(-1), Today.AddDays(-10), ContractStatus.Expired);
        await Refused(await Draft(token, expired.Room, next, Today.AddDays(-20)), HttpStatusCode.Conflict, "CONTRACT_OVERLAP");
        await Done(await Draft(token, expired.Room, next, Today.AddDays(-9)));

        // Nobody ever moved in under it, so nothing was charged: it can be written again for the same days.
        var mistaken = await Room(Today.AddDays(-20), Today.AddMonths(6));
        await Done(await Terminate(token, mistaken.Contract));
        await Done(await Draft(token, mistaken.Room, next, Today.AddDays(-20)));
    }

    [Fact]
    public async Task ADraftWrittenBeforeTheOldContractEndedCannotTakeItsDays()
    {
        var token = await Login();
        var place = await Room(Today.AddYears(-1), Today.AddDays(-10), ContractStatus.Expired);
        var draft = await Db(async db =>
        {
            var contract = new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], place.House, place.Room, place.Holder,
                Today.AddDays(-30), Today.AddMonths(6), 3_000_000m, 2_000_000m, 5, Owner, DateTime.UtcNow);
            db.Add(contract);
            await db.SaveChangesAsync();
            return contract.Id;
        });
        await Refused(await Activate(token, draft), HttpStatusCode.Conflict, "CONTRACT_OVERLAP");
    }

    [Fact]
    public async Task AClosedRoomOrHouseGetsNoContractInForce()
    {
        var token = await Login();
        var draft = await Room(Today, Today.AddMonths(6), ContractStatus.Draft);
        var expired = await Room(Today.AddYears(-1), Today.AddDays(-1), ContractStatus.Expired);
        await Db(async db =>
        {
            (await db.Rooms.FindAsync(draft.Room))!.Deactivate(DateTime.UtcNow);
            (await db.MiniHouses.FindAsync(expired.House))!.Deactivate(DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });
        await Refused(await Activate(token, draft.Contract), HttpStatusCode.Conflict, "ROOM_INACTIVE");
        Assert.Equal(HttpStatusCode.Conflict, (await Renew(token, expired.Contract, Today.AddYears(1))).StatusCode);
        Assert.Equal("Expired", await Status(token, expired.Contract));
    }

    [Fact]
    public async Task ARenewalIsForATenantWhoStaysAndForDaysToCome()
    {
        var token = await Login();
        var expired = await Room(Today.AddYears(-1), Today.AddMonths(-2), ContractStatus.Expired);
        var refused = await Refused(await Renew(token, expired.Contract, Today.AddMonths(-1)), HttpStatusCode.BadRequest, "MSG03");
        Assert.Equal("newEndDate", refused.GetProperty("field").GetString());

        // The holder moved to another room of the same owner: the contract of the empty room is not extended for them.
        var moved = await Room(Today.AddMonths(-3), Today.AddMonths(1), leftOn: Today.AddDays(-3));
        await Refused(await Renew(token, moved.Contract, Today.AddYears(1)), HttpStatusCode.Conflict, "CONTRACT_HOLDER_LEFT");
    }

    [Fact]
    public async Task ARenewalIsNotRenewedBeforeItStartsAndEndingItEndsTheWholeTenancy()
    {
        var token = await Login();
        var place = await Room(Today.AddMonths(-3), Today.AddMonths(1));
        var second = (await Done(await Renew(token, place.Contract, Today.AddMonths(7)))).GetProperty("id").GetGuid();
        await Refused(await Renew(token, second, Today.AddMonths(13)), HttpStatusCode.Conflict, "CONTRACT_NOT_STARTED");

        // Renewed twice before this rule existed: none of the three stays in force.
        var third = await Db(async db =>
        {
            var renewal = (await db.Contracts.FindAsync(second))!;
            renewal.MarkRenewed(DateTime.UtcNow);
            await db.SaveChangesAsync();
            var contract = new RentalContract(Guid.NewGuid(), $"T-{Guid.NewGuid():N}"[..20], place.House, place.Room, place.Holder,
                renewal.EndDate.AddDays(1), renewal.EndDate.AddMonths(6), 3_000_000m, 2_000_000m, 5, Owner, DateTime.UtcNow,
                renewedFromId: second, status: ContractStatus.Active);
            db.Add(contract);
            await db.SaveChangesAsync();
            return contract.Id;
        });
        await Done(await Terminate(token, third));
        Assert.Equal(("Terminated", "Terminated"), (await Status(token, second), await Status(token, place.Contract)));
    }

    [Fact]
    public async Task ADraftHasNoDepositToSettle()
    {
        var token = await Login();
        var draft = await Room(Today, Today.AddMonths(6), ContractStatus.Draft);
        await Refused(await Terminate(token, draft.Contract, 2_000_000m), HttpStatusCode.BadRequest, "MSG03");
        await Done(await Terminate(token, draft.Contract));
    }

    [Fact]
    public async Task RepairCostsNotCollectedYetAreShownWhenTheContractEnds()
    {
        var token = await Login();
        var place = await Room(Today.AddMonths(-3), Today.AddMonths(6), leftOn: Today.AddDays(-1));
        await Db(async db =>
        {
            var request = new MaintenanceRequest(Guid.NewGuid(), $"YC-T-{Guid.NewGuid():N}"[..20], place.Room, place.Holder,
                "Plumbing", "Vòi nước hỏng", "Vòi nước bồn rửa bị gãy", "Medium", null, DateTime.UtcNow);
            var cost = new MaintenanceAssessment(Guid.NewGuid(), request.Id, CostParty.Resident, 150_000m, 0m, 150_000m, null, Owner, DateTime.UtcNow);
            cost.ChargeTo(place.Contract);   // set when the cost was agreed, while the holder still lived there
            db.AddRange(request, cost);
            return await db.SaveChangesAsync();
        });
        var preview = await Done(await _client.Get($"/api/v1/contracts/{place.Contract}/holder-change", token));
        Assert.Equal((0, 150_000m), (preview.GetProperty("unpaidCount").GetInt32(), preview.GetProperty("pendingRepairAmount").GetDecimal()));

        await Done(await Terminate(token, place.Contract));
        var history = await Done(await _client.Get($"/api/v1/contracts/{place.Contract}/history", token));
        Assert.Equal("Trả phòng. Còn 150.000đ chi phí sửa chữa chưa thu", history.EnumerateArray().Last().GetProperty("detail").GetString());
    }
}
