using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using SmartLiving.Tests.Occupancies;
using Xunit;

namespace SmartLiving.Tests.Residents;

/// <summary>A resident sees their own room, bills, payments and utilities, and nothing of other residents.</summary>
public sealed class ResidentPortalApiTests(OccupancyApiFactory factory) : IClassFixture<OccupancyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Data(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");

    private async Task<string> Login(string email)
    {
        using var response = await _client.Post("/api/v1/auth/login", new { email, password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Data(response)).GetProperty("accessToken").GetString()!;
    }

    /// <summary>A resident account living in a new room with a contract, one unpaid and one paid month, and readings.</summary>
    private async Task<(string Email, Guid DueId, Guid PaidDueId)> Tenant()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var now = DateTime.UtcNow;
        var owner = DatabaseInitializer.DemoIds.Owner;

        var userId = Guid.NewGuid();
        var email = $"{userId:N}@example.com";
        db.Users.Add(new User(userId, email, "Lê Thị Cẩm", null, UserRoles.Resident, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, now));
        var house = new MiniHouse(Guid.NewGuid(), owner, $"Nhà trọ {userId:N}", "56 Nguyễn Văn Cừ", null, "Ninh Kiều", "Cần Thơ", null, null, now);
        var room = new Room(Guid.NewGuid(), house.Id, "C101", 1, 20m, 2_500_000m, 2, now);
        var resident = new Resident(Guid.NewGuid(), owner, userId, "Lê Thị Cẩm", Random.Shared.NextInt64(100_000_000_000, 999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture), "0912345678", null, null, now);
        var occupancy = new Occupancy(Guid.NewGuid(), room.Id, resident.Id, new DateOnly(2026, 8, 1), true, null, null, OccupancyStatus.Active, now);
        var contract = new RentalContract(Guid.NewGuid(), $"HD-{userId:N}"[..20], house.Id, room.Id, resident.Id, new DateOnly(2026, 8, 1),
            new DateOnly(2027, 7, 31), 2_500_000m, 2_500_000m, 5, owner, now, status: ContractStatus.Active);
        var unpaid = new MonthlyDue(Guid.NewGuid(), contract.Id, null, "2026-10", 2_500_000m, 300_000m, 0m, new DateOnly(2026, 10, 5), now);
        var paid = new MonthlyDue(Guid.NewGuid(), contract.Id, null, "2026-09", 2_500_000m, 250_000m, 0m, new DateOnly(2026, 9, 5), now);
        db.AddRange(house, room, resident, occupancy, contract, unpaid, paid,
            new Payment(Guid.NewGuid(), paid.Id, paid.TotalAmount, PaymentMethod.Cash, null, now, owner, now),
            new MeterReading(Guid.NewGuid(), room.Id, UtilityType.Electricity, "2026-10", ReadingKind.Periodic, 100m, 160m, owner, now));
        // The payments feature records settlement; here the September due is simply settled.
        db.Entry(paid).Property(x => x.PaidAmount).CurrentValue = paid.TotalAmount;
        db.Entry(paid).Property(x => x.Status).CurrentValue = MonthlyDueStatus.Paid;
        await db.SaveChangesAsync();
        return (email, unpaid.Id, paid.Id);
    }

    [Fact]
    public async Task AResidentSeesTheirRoomBillsPaymentsAndUtilities()
    {
        var (email, dueId, paidId) = await Tenant();
        var token = await Login(email);

        var home = await Data(await _client.Get("/api/v1/me/home", token));
        Assert.Equal("Lê Thị Cẩm", home.GetProperty("fullName").GetString());
        Assert.Equal("C101", home.GetProperty("roomCode").GetString());
        Assert.True(home.GetProperty("isRepresentative").GetBoolean());
        Assert.Equal(2_500_000m, home.GetProperty("monthlyRent").GetDecimal());
        Assert.Equal(1, home.GetProperty("unpaidCount").GetInt32());
        Assert.Equal(2_800_000m, home.GetProperty("unpaidAmount").GetDecimal());

        var dues = (await Data(await _client.Get("/api/v1/me/dues", token))).EnumerateArray().ToList();
        Assert.Equal(2, dues.Count);
        var unpaid = Assert.Single(dues, d => d.GetProperty("id").GetGuid() == dueId);
        Assert.Equal(2_800_000m, unpaid.GetProperty("remainingAmount").GetDecimal());
        Assert.Empty(unpaid.GetProperty("payments").EnumerateArray());
        var paid = Assert.Single(dues, d => d.GetProperty("id").GetGuid() == paidId);
        Assert.Single(paid.GetProperty("payments").EnumerateArray());

        var utilities = await Data(await _client.Get("/api/v1/me/utilities", token));
        var reading = Assert.Single(utilities.GetProperty("readings").EnumerateArray());
        Assert.Equal(60m, reading.GetProperty("consumption").GetDecimal());
    }

    [Fact]
    public async Task AFormerTenantDoesNotSeeTheRoomsLaterReadings()
    {
        var (email, _, _) = await Tenant();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
            var userId = (await db.Users.SingleAsync(u => u.Email == email)).Id;
            var residentId = (await db.Residents.SingleAsync(r => r.UserId == userId)).Id;
            var stay = await db.Occupancies.SingleAsync(o => o.ResidentId == residentId);
            stay.CheckOut(new DateOnly(2026, 10, 25), DateTime.UtcNow);
            db.Add(new MeterReading(Guid.NewGuid(), stay.RoomId, UtilityType.Electricity, "2026-11", ReadingKind.Periodic, 160m, 230m,
                DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }

        // BR-05: October (lived there until the 25th) stays visible; November belongs to whoever lives there next.
        var readings = (await Data(await _client.Get("/api/v1/me/utilities", await Login(email)))).GetProperty("readings").EnumerateArray();
        Assert.Equal("2026-10", Assert.Single(readings).GetProperty("periodMonth").GetString());
    }

    [Fact]
    public async Task AnotherResidentDoesNotSeeTheirData()
    {
        var (_, dueId, _) = await Tenant();
        var (otherEmail, _, _) = await Tenant();
        var token = await Login(otherEmail);

        var dues = await Data(await _client.Get("/api/v1/me/dues", token));
        Assert.DoesNotContain(dues.EnumerateArray(), d => d.GetProperty("id").GetGuid() == dueId);
    }

    [Fact]
    public async Task AResidentWithoutARecordSeesAnEmptyHome()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var id = Guid.NewGuid();
        var email = $"{id:N}@example.com";
        db.Users.Add(new User(id, email, "Người mới", null, UserRoles.Resident, DatabaseInitializer.DemoPasswordHash, UserStatus.Active, DateTime.UtcNow));
        await db.SaveChangesAsync();

        var token = await Login(email);
        var home = await Data(await _client.Get("/api/v1/me/home", token));
        Assert.Equal(JsonValueKind.Null, home.GetProperty("roomCode").ValueKind);
        Assert.Empty((await Data(await _client.Get("/api/v1/me/dues", token))).EnumerateArray());
    }

    [Theory]
    [InlineData("demo@smartliving.local")]
    [InlineData("admin@smartliving.local")]
    [InlineData("technician@smartliving.local")]
    public async Task OnlyResidentsUseThePortalRoutes(string email)
    {
        var token = await Login(email);
        foreach (var path in new[] { "/api/v1/me/home", "/api/v1/me/dues", "/api/v1/me/utilities" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.Get(path, token)).StatusCode);
        }
    }

    [Fact]
    public async Task AnonymousRequestRequiresLogin() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/me/home")).StatusCode);
}
