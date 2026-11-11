using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Maintenance;
using Xunit;

namespace SmartLiving.Tests.Ai;

public sealed class DeleteDiagnosisTests(AiApiFixture fx) : IClassFixture<AiApiFixture>
{
    private readonly HttpClient _client = fx.App.CreateClient();

    private async Task<T> Db<T>(Func<SmartLivingDbContext, Task<T>> work)
    {
        await fx.Base.SeedAsync();
        using var scope = fx.App.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private Task<Guid> Diagnosis(string residentEmail, int daysAgo, Guid? roomId = null) => Db(async db =>
    {
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == residentEmail);
        var resident = await db.Residents.AsNoTracking().SingleAsync(r => r.UserId == user.Id);
        var d = new AiDiagnosis(Guid.NewGuid(), resident.Id, roomId ?? MaintenanceApiFactory.RoomA101, "private/test/x.jpg", "Máy lạnh",
            DateTime.UtcNow.AddDays(-daysAgo));
        d.RecordResult("AC_NOT_COOLING", 0.9m, "Vệ sinh lưới lọc", "ai-service", false);
        db.Add(d);
        await db.SaveChangesAsync();
        return d.Id;
    });

    private Task<bool> Exists(Guid id) => Db(db => db.Set<AiDiagnosis>().AnyAsync(d => d.Id == id));

    private async Task<HttpResponseMessage> Delete(string email, string path)
    {
        await fx.Base.SeedAsync();
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await fx.Base.TokenAsync(_client, email));
        return await _client.SendAsync(request);
    }

    private static async Task<JsonElement> Body(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<JsonElement>())!;

    [Fact]
    public async Task AResidentDeletesTheirOwnDiagnosisOnce()
    {
        var id = await Diagnosis(MaintenanceApiFactory.ResidentEmail, 1);

        var deleted = await Delete(MaintenanceApiFactory.ResidentEmail, $"/api/v1/ai/diagnoses/{id}");
        var again = await Delete(MaintenanceApiFactory.ResidentEmail, $"/api/v1/ai/diagnoses/{id}");

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.False(await Exists(id));
    }

    [Fact]
    public async Task NobodyElseCanDeleteIt()
    {
        var id = await Diagnosis(MaintenanceApiFactory.ResidentEmail, 1);

        Assert.Equal(HttpStatusCode.NotFound, (await Delete(MaintenanceApiFactory.Resident2Email, $"/api/v1/ai/diagnoses/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Delete(MaintenanceApiFactory.OwnerEmail, $"/api/v1/ai/diagnoses/{id}")).StatusCode);
        Assert.True(await Exists(id));
    }

    [Fact]
    public async Task ADiagnosisSentWithAMaintenanceRequestIsKept()
    {
        var id = await Diagnosis(MaintenanceApiFactory.ResidentEmail, 1);
        var token = await fx.Base.TokenAsync(_client, MaintenanceApiFactory.ResidentEmail);
        var created = await _client.PostForm("/api/v1/maintenance/requests", token, new Dictionary<string, string?>
        {
            ["category"] = "AirConditioner", ["title"] = "Máy lạnh không mát", ["description"] = "Theo chẩn đoán AI.", ["aiDiagnosisId"] = id.ToString(),
        });
        var requestNo = (await Body(created)).GetProperty("data").GetProperty("requestNo").GetString();

        var response = await Delete(MaintenanceApiFactory.ResidentEmail, $"/api/v1/ai/diagnoses/{id}");
        var cleanAll = await Delete(MaintenanceApiFactory.ResidentEmail, "/api/v1/ai/diagnoses?olderThanDays=0");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await Body(response);
        Assert.Equal("DIAGNOSIS_LINKED", error.GetProperty("code").GetString());
        Assert.Contains(requestNo!, error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, cleanAll.StatusCode);
        Assert.True(await Exists(id));
    }

    [Fact]
    public async Task OldDiagnosesAreCleanedUpButRecentOnesAndOtherResidentsAreKept()
    {
        var old = await Diagnosis(MaintenanceApiFactory.ResidentEmail, 40);
        var recent = await Diagnosis(MaintenanceApiFactory.ResidentEmail, 2);
        var theirs = await Diagnosis(MaintenanceApiFactory.Resident2Email, 40, MaintenanceApiFactory.RoomA102);

        var response = await Delete(MaintenanceApiFactory.ResidentEmail, "/api/v1/ai/diagnoses?olderThanDays=30");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await Body(response)).GetProperty("data").GetProperty("deletedCount").GetInt32() >= 1);
        Assert.False(await Exists(old));
        Assert.True(await Exists(recent));
        Assert.True(await Exists(theirs));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3651)]
    public async Task AnInvalidAgeIsRejected(int days)
    {
        var response = await Delete(MaintenanceApiFactory.ResidentEmail, $"/api/v1/ai/diagnoses?olderThanDays={days}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("olderThanDays", (await Body(response)).GetProperty("field").GetString());
    }
}
