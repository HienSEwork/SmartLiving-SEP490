using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.MiniHouses;

/// <summary>
/// FE-03 UC-14 Deactivate Mini-House: BR-12 (no occupied room, no Active contract) and the audit trail of deactivation
/// and reactivation (BR-44). Uses the occupancy factory, whose SQLite model accepts contract rows.
/// </summary>
public sealed class MiniHouseDeactivationTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Body(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<string> Login()
    {
        using var response = await _client.Post("/api/v1/auth/login",
            new { email = "demo@smartliving.local", password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Body(response)).GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private async Task<HttpResponseMessage> Deactivate(Guid houseId, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/minihouses/{houseId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private Task<int> AuditCount(Guid houseId, string action) =>
        Db(db => Task.FromResult(db.AuditLogs.Count(a => a.EntityId == houseId.ToString() && a.Action == action)));

    /// <summary>A Mini-House of the demo owner with one empty room holding a signed (Active) contract.</summary>
    private Task<(Guid House, Guid Contract)> HouseWithSignedContract() => Db(async db =>
    {
        var now = DateTime.UtcNow;
        var today = VietnamTime.DateOf(now);
        var houseId = Guid.NewGuid();
        db.MiniHouses.Add(new MiniHouse(houseId, DatabaseInitializer.DemoIds.Owner, $"Nhà trọ {houseId:N}",
            "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ", null, null, now));
        var room = new Room(Guid.NewGuid(), houseId, "A101", 1, 20m, 3_000_000m, 2, now);
        var residentId = Guid.NewGuid();
        db.Rooms.Add(room);
        db.Residents.Add(new Resident(residentId, DatabaseInitializer.DemoIds.Owner, null, $"Cư dân {residentId:N}",
            residentId.ToString("N")[..12], "0901234567", null, null, now));
        var contract = new RentalContract(Guid.NewGuid(), $"HD-MH-{residentId.ToString("N")[..8]}", houseId, room.Id, residentId,
            today, today.AddMonths(12), 3_000_000m, 3_000_000m, 5, DatabaseInitializer.DemoIds.Owner, now, status: ContractStatus.Active);
        db.Contracts.Add(contract);
        await db.SaveChangesAsync();
        return (houseId, contract.Id);
    });

    [Fact]
    public async Task SignedContractBlocksDeactivationEvenBeforeAnyoneMovesIn()
    {
        var token = await Login();
        var (houseId, contractId) = await HouseWithSignedContract();

        using var blocked = await Deactivate(houseId, token);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("MINIHOUSE_HAS_ACTIVE_CONTRACTS", (await Body(blocked)).GetProperty("code").GetString());
        Assert.Equal(0, await AuditCount(houseId, "MINIHOUSE_DEACTIVATED"));

        await Db(async db =>
        {
            db.Contracts.Single(c => c.Id == contractId).Terminate("Test: contract ended", DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });
        using var done = await Deactivate(houseId, token);
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
    }

    [Fact]
    public async Task DeactivationAndReactivationAreWrittenToTheAuditLog()
    {
        var token = await Login();
        var (houseId, contractId) = await HouseWithSignedContract();
        await Db(async db =>
        {
            db.Contracts.Single(c => c.Id == contractId).Terminate("Test: contract ended", DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.OK, (await Deactivate(houseId, token)).StatusCode);
        Assert.Equal(1, await AuditCount(houseId, "MINIHOUSE_DEACTIVATED"));

        using var reactivated = await _client.Post($"/api/v1/minihouses/{houseId}/activate", new { }, token);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        Assert.Equal(1, await AuditCount(houseId, "MINIHOUSE_ACTIVATED"));
    }
}
