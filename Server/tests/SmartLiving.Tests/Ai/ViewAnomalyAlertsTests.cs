using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Maintenance;
using Xunit;

namespace SmartLiving.Tests.Ai;

public sealed class ViewAnomalyAlertsTests(AiApiFixture fx) : IClassFixture<AiApiFixture>
{
    private static readonly string ThisMonth = DateTime.UtcNow.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private static readonly string LastYear = DateTime.UtcNow.AddYears(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private static readonly string TwoYearsAgo = DateTime.UtcNow.AddYears(-2).ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private readonly HttpClient _client = fx.App.CreateClient();

    private async Task<Guid> Alert(Guid roomId, string type, string period, string severity)
    {
        await fx.Base.SeedAsync();
        using var scope = fx.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var reading = new MeterReading(Guid.NewGuid(), roomId, type, period, ReadingKind.Periodic, 1000, 1330,
            DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow);
        var alert = new AiAnomalyAlert(Guid.NewGuid(), roomId, reading.Id, type, 150, 330, 120, severity, DateTime.UtcNow);
        db.MeterReadings.Add(reading);
        db.AiAnomalyAlerts.Add(alert);
        await db.SaveChangesAsync();
        return alert.Id;
    }

    private async Task<HttpResponseMessage> Get(string? email, string query = "")
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/ai/anomalies{query}");
        if (email is not null)
        {
            await fx.Base.SeedAsync();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await fx.Base.TokenAsync(_client, email));
        }
        return await _client.SendAsync(request);
    }

    private async Task<List<JsonElement>> List(string email, string query = "")
    {
        var response = await Get(email, query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").EnumerateArray().ToList();
    }

    private static IEnumerable<Guid> Ids(List<JsonElement> rows) => rows.Select(r => r.GetProperty("id").GetGuid());

    [Fact]
    public async Task OwnerSeesTheAlertsOfTheirRoomsWithTheDetailsTheResidentNeeds()
    {
        var a101 = await Alert(MaintenanceApiFactory.RoomA101, UtilityType.Electricity, TwoYearsAgo, AlertSeverity.High);
        var a102 = await Alert(MaintenanceApiFactory.RoomA102, UtilityType.Water, TwoYearsAgo, AlertSeverity.Medium);

        var owner = await List(MaintenanceApiFactory.OwnerEmail);
        var other = await List(MaintenanceApiFactory.OtherOwnerEmail);

        Assert.Contains(a101, Ids(owner));
        Assert.Contains(a102, Ids(owner));
        Assert.DoesNotContain(a101, Ids(other));
        var row = owner.Single(r => r.GetProperty("id").GetGuid() == a101);
        Assert.Equal("A101", row.GetProperty("roomCode").GetString());
        Assert.Equal("Riverside", row.GetProperty("miniHouseName").GetString());
        Assert.Equal(TwoYearsAgo, row.GetProperty("periodMonth").GetString());
        Assert.Equal(150m, row.GetProperty("baselineValue").GetDecimal());
        Assert.Equal(330m, row.GetProperty("currentValue").GetDecimal());
        Assert.Equal(AlertSeverity.High, row.GetProperty("severity").GetString());
    }

    [Fact]
    public async Task ResidentSeesOnlyTheirRoomAndOnlySinceTheyMovedIn()
    {
        var mine = await Alert(MaintenanceApiFactory.RoomA101, UtilityType.Electricity, ThisMonth, AlertSeverity.Low);
        var previousTenant = await Alert(MaintenanceApiFactory.RoomA101, UtilityType.Electricity, LastYear, AlertSeverity.High);
        var neighbour = await Alert(MaintenanceApiFactory.RoomA102, UtilityType.Electricity, ThisMonth, AlertSeverity.High);

        var rows = Ids(await List(MaintenanceApiFactory.ResidentEmail)).ToList();

        Assert.Contains(mine, rows);
        Assert.DoesNotContain(previousTenant, rows);
        Assert.DoesNotContain(neighbour, rows);
    }

    [Fact]
    public async Task FiltersNarrowTheListAndInvalidValuesAreRejected()
    {
        var water = await Alert(MaintenanceApiFactory.RoomA102, UtilityType.Water, LastYear, AlertSeverity.High);
        var power = await Alert(MaintenanceApiFactory.RoomA102, UtilityType.Electricity, LastYear, AlertSeverity.Low);

        var waterHigh = Ids(await List(MaintenanceApiFactory.OwnerEmail, "?utilityType=water&severity=HIGH&status=Open")).ToList();
        var invalid = await Get(MaintenanceApiFactory.OwnerEmail, "?severity=Critical");

        Assert.Contains(water, waterHigh);
        Assert.DoesNotContain(power, waterHigh);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var error = await invalid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("MSG03", error.GetProperty("code").GetString());
        Assert.Equal("severity", error.GetProperty("field").GetString());
    }

    private async Task<HttpResponseMessage> Dismiss(string email, Guid id)
    {
        await fx.Base.SeedAsync();
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/ai/anomalies/{id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await fx.Base.TokenAsync(_client, email));
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task OnlyTheOwnerHidesAnAlertAndItStaysInTheHistory()
    {
        var id = await Alert(MaintenanceApiFactory.RoomA101, UtilityType.Water, ThisMonth, AlertSeverity.High);

        var resident = await Dismiss(MaintenanceApiFactory.ResidentEmail, id);
        var otherOwner = await Dismiss(MaintenanceApiFactory.OtherOwnerEmail, id);
        var owner = await Dismiss(MaintenanceApiFactory.OwnerEmail, id);

        Assert.Equal(HttpStatusCode.Forbidden, resident.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherOwner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, owner.StatusCode);
        Assert.DoesNotContain(id, Ids(await List(MaintenanceApiFactory.OwnerEmail)));
        Assert.DoesNotContain(id, Ids(await List(MaintenanceApiFactory.ResidentEmail)));
        Assert.Contains(id, Ids(await List(MaintenanceApiFactory.OwnerEmail, "?status=Dismissed")));
        Assert.Equal(HttpStatusCode.NotFound, (await Dismiss(MaintenanceApiFactory.OwnerEmail, Guid.NewGuid())).StatusCode);
    }

    [Fact]
    public async Task OnlyOwnersAndResidentsCanViewAlerts()
    {
        var homeless = await fx.Base.CreateUserAsync(UserRoles.Resident);
        var technician = await fx.Base.CreateUserAsync(UserRoles.Technician);

        Assert.Empty(await List(homeless));
        Assert.Equal(HttpStatusCode.Forbidden, (await Get(technician)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(null)).StatusCode);
    }
}
