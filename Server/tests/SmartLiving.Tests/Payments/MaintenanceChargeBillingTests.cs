using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using Xunit;

namespace SmartLiving.Tests.Payments;

/// <summary>
/// FE-13 × FE-23: the repair cost a resident bears is added to their next new monthly due, collected with it and
/// released when that due is deleted. A fixture of its own, so the charges never change the amounts other tests expect.
/// </summary>
public sealed class MaintenanceChargeBillingTests(PaymentApiFactory factory) : IClassFixture<PaymentApiFactory>
{
    private const decimal Rent = 3_500_000m;
    private const decimal Repair = 150_000m;

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body = null)
    {
        await factory.SeedAsync();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await factory.TokenAsync(_client, PaymentApiFactory.OwnerEmail));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return await _client.SendAsync(request);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
    }

    private async Task<T> WithDbAsync<T>(Func<SmartLivingDbContext, Task<T>> work)
    {
        using var scope = factory.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    /// <summary>A closed repair of A101 whose cost the resident partly bears (Pending).</summary>
    private Task<Guid> AddChargeAsync(decimal share) => WithDbAsync(async db =>
    {
        var contract = await db.Contracts.SingleAsync(c => c.Id == PaymentApiFactory.ContractA101);
        var now = DateTime.UtcNow;
        var request = new MaintenanceRequest(Guid.NewGuid(), $"YC-T-{Guid.NewGuid():N}"[..20], contract.RoomId, contract.ResidentId,
            "Electrical", "Ổ điện cháy", "Cư dân làm chập ổ điện.", MaintenancePriority.High, null, now);
        var assessment = new MaintenanceAssessment(Guid.NewGuid(), request.Id, CostParty.Shared, 0, share * 2, share, null,
            DatabaseInitializer.DemoIds.Owner, now);
        // The assessment records the room head's contract the share goes on (FE-13).
        assessment.ChargeTo(contract.Id);
        db.Add(request);
        db.Add(assessment);
        await db.SaveChangesAsync();
        return assessment.Id;
    });

    private Task<MaintenanceAssessment> ChargeAsync(Guid id) =>
        WithDbAsync(db => db.Set<MaintenanceAssessment>().AsNoTracking().SingleAsync(a => a.Id == id));

    private static JsonElement A101(JsonElement array) =>
        array.EnumerateArray().Single(d => d.GetProperty("roomCode").GetString() == "A101");

    [Fact]
    public async Task APendingRepairChargeGoesOnTheNextDueIsCollectedWithItAndReleasedWhenTheDueIsDeleted()
    {
        await factory.SeedAsync();
        var charge = await AddChargeAsync(Repair);
        var period = VietnamTime.DateOf(DateTime.UtcNow).AddMonths(-4).ToString("yyyy-MM", CultureInfo.InvariantCulture);

        // The preview shows the charge the new due will carry.
        var preview = A101(await Data(await Send(HttpMethod.Get, $"/api/v1/dues/preview?period={period}")));
        Assert.Equal(Repair, preview.GetProperty("otherAmount").GetDecimal());
        Assert.Equal(Rent + Repair, preview.GetProperty("totalAmount").GetDecimal());

        // Generating adds it to the due and marks it billed on that due.
        var due = A101((await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", new { period }))).GetProperty("created"));
        var dueId = due.GetProperty("id").GetGuid();
        Assert.Equal(Repair, due.GetProperty("otherAmount").GetDecimal());
        Assert.Equal(Rent + Repair, due.GetProperty("totalAmount").GetDecimal());
        var billed = await ChargeAsync(charge);
        Assert.Equal(ResidentShareStatus.Billed, billed.ShareStatus);
        Assert.Equal(dueId, billed.MonthlyDueId);

        // A billed charge is no longer settled by hand, and never goes on a second due.
        var settle = await Send(HttpMethod.Post, $"/api/v1/maintenance/history/{billed.RequestId}/resident-share", new { outcome = "Collected" });
        Assert.Equal(HttpStatusCode.Conflict, settle.StatusCode);
        var nextPeriod = VietnamTime.DateOf(DateTime.UtcNow).AddMonths(-3).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var next = A101((await Data(await Send(HttpMethod.Get, $"/api/v1/dues/preview?period={nextPeriod}"))));
        Assert.Equal(0m, next.GetProperty("otherAmount").GetDecimal());

        // Deleting the due releases the charge for the next due.
        var deleted = await Send(HttpMethod.Delete, $"/api/v1/dues/{dueId}", new { reason = "Tạo nhầm kỳ thu" });
        Assert.True(deleted.IsSuccessStatusCode, await deleted.Content.ReadAsStringAsync());
        var released = await ChargeAsync(charge);
        Assert.Equal(ResidentShareStatus.Pending, released.ShareStatus);
        Assert.Null(released.MonthlyDueId);

        // Billed again and paid in full: the charge is collected with the due.
        due = A101((await Data(await Send(HttpMethod.Post, "/api/v1/dues/generate", new { period }))).GetProperty("created"));
        dueId = due.GetProperty("id").GetGuid();
        await Data(await Send(HttpMethod.Post, $"/api/v1/dues/{dueId}/payments",
            new { amount = Rent + Repair / 2, method = "Cash", paidAt = DateTime.UtcNow }));
        Assert.Equal(ResidentShareStatus.Billed, (await ChargeAsync(charge)).ShareStatus);     // partly paid: still billed
        await Data(await Send(HttpMethod.Post, $"/api/v1/dues/{dueId}/payments",
            new { amount = Repair / 2, method = "Cash", paidAt = DateTime.UtcNow }));
        var collected = await ChargeAsync(charge);
        Assert.Equal(ResidentShareStatus.Collected, collected.ShareStatus);
        Assert.Equal(dueId, collected.MonthlyDueId);
        Assert.NotNull(collected.SettledAt);
    }
}
