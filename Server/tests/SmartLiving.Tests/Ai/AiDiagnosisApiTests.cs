using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Ai;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Maintenance;
using Xunit;

namespace SmartLiving.Tests.Ai;

public sealed class FakeAiClient : IAiDiagnosisClient
{
    public AiDiagnosisResult? Next { get; set; }
    public bool Unreadable { get; set; }
    public string? LastNote { get; private set; }

    public Task<AiDiagnosisResult> DiagnoseAsync(Stream image, string? description, CancellationToken cancellationToken)
    {
        LastNote = description;
        if (Unreadable)
        {
            throw new HttpRequestException("unreadable", null, HttpStatusCode.UnprocessableEntity);
        }
        return Next is { } result ? Task.FromResult(result) : throw new HttpRequestException("AI service is down");
    }

    public bool AnomalyDown { get; set; }
    public List<IReadOnlyList<decimal>> AnomalyCalls { get; } = [];

    public Task<AiAnomalyResult> DetectAnomalyAsync(string utilityType, IReadOnlyList<decimal> readings, CancellationToken cancellationToken)
    {
        if (AnomalyDown)
        {
            throw new HttpRequestException("AI service is down");
        }
        AnomalyCalls.Add(readings);
        var history = readings.Take(readings.Count - 1).Order().ToList();
        var baseline = history[history.Count / 2];
        var deviation = baseline == 0 ? 0 : Math.Round((readings[^1] - baseline) / baseline * 100, 2);
        var severity = deviation >= 100 ? "HIGH" : deviation >= 70 ? "MEDIUM" : deviation >= 40 ? "LOW" : null;
        return Task.FromResult(new AiAnomalyResult(severity is not null, severity, baseline, deviation, "fake"));
    }
}

public sealed class AiApiFixture : IDisposable
{
    public MaintenanceApiFactory Base { get; } = new();
    public FakeAiClient Ai { get; } = new();
    public WebApplicationFactory<Program> App { get; }

    public AiApiFixture()
    {
        App = Base.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IAiDiagnosisClient>();
            s.AddSingleton<IAiDiagnosisClient>(Ai);
        }));
    }

    public void Dispose()
    {
        App.Dispose();
        Base.Dispose();
    }
}

public sealed class AiDiagnosisApiTests(AiApiFixture fx) : IClassFixture<AiApiFixture>
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private readonly HttpClient _client = fx.App.CreateClient();

    private async Task<string> Token(string email)
    {
        await fx.Base.SeedAsync();
        return await fx.Base.TokenAsync(_client, email);
    }

    private async Task<HttpResponseMessage> Diagnose(string email, byte[]? image = null, string? description = null,
        string? equipment = null, string fileName = "ac.jpg")
    {
        var token = await Token(email);
        using var form = new MultipartFormDataContent();
        if (image is not null)
        {
            var file = new ByteArrayContent(image);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(file, "image", fileName);
        }
        if (description is not null)
        {
            form.Add(new StringContent(description), "description");
        }
        if (equipment is not null)
        {
            form.Add(new StringContent(equipment), "equipmentType");
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/ai/diagnoses") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response) => (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");

    private static List<string> Steps(JsonElement data) => data.GetProperty("steps").EnumerateArray().Select(s => s.GetString()!).ToList();

    private async Task<T> Query<T>(Func<SmartLivingDbContext, Task<T>> query)
    {
        using var scope = fx.App.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    [Theory]
    [InlineData("PLUMBING", "Máy lạnh / điều hoà", "Vòi nước / bồn / ống nước")]
    [InlineData("PLUMBING", null, "Vòi nước / bồn / ống nước")]
    [InlineData("OTHER", "Bình nóng lạnh", "Bình nóng lạnh")]
    [InlineData("OTHER", null, "Khác")]
    [InlineData(null, "Bình nóng lạnh", "Bình nóng lạnh")]
    public async Task TheEquipmentSeenInThePhotoWinsOverTheResidentChoice(string? seen, string? chosen, string expected)
    {
        fx.Ai.Next = new AiDiagnosisResult("POSSIBLE_WATER_LEAK", 0.95, ["Khoá van nước tổng"], true, seen);

        var data = await Data(await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg, equipment: chosen));

        Assert.Equal(expected, data.GetProperty("equipmentType").GetString());
    }

    [Fact]
    public async Task ResidentGetsADiagnosisWithGuidanceForTheirRoom()
    {
        fx.Ai.Next = new AiDiagnosisResult("AC_NOT_COOLING", 0.92, ["Vệ sinh lưới lọc", "Kiểm tra remote ở chế độ Cool"], false);

        var response = await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg, "Máy lạnh không mát", "Máy lạnh");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var data = await Data(response);
        Assert.Equal("AC_NOT_COOLING", data.GetProperty("faultLabel").GetString());
        Assert.Equal(0.92m, data.GetProperty("confidence").GetDecimal());
        Assert.Equal(["Vệ sinh lưới lọc", "Kiểm tra remote ở chế độ Cool"], Steps(data));
        Assert.False(data.GetProperty("needsTechnician").GetBoolean());
        Assert.False(data.GetProperty("fallback").GetBoolean());
        Assert.Equal(MaintenanceApiFactory.RoomA101, data.GetProperty("roomId").GetGuid());
        Assert.Equal("Máy lạnh. Máy lạnh không mát", fx.Ai.LastNote);

        var id = data.GetProperty("id").GetGuid();
        var saved = await Query(db => db.Set<AiDiagnosis>().AsNoTracking().SingleAsync(d => d.Id == id));
        Assert.Equal("Máy lạnh", saved.EquipmentType);
        Assert.StartsWith("private/", saved.ImageUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LowConfidenceRecommendsATechnician()
    {
        fx.Ai.Next = new AiDiagnosisResult("UNKNOWN", 0.31, ["Tắt thiết bị"], false);

        var data = await Data(await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg));

        Assert.True(data.GetProperty("needsTechnician").GetBoolean());
        Assert.False(data.GetProperty("fallback").GetBoolean());
        Assert.Contains(Steps(data), s => s.Contains("yêu cầu sửa chữa", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AConfidentButDangerousFaultStillAsksForATechnician()
    {
        fx.Ai.Next = new AiDiagnosisResult("POSSIBLE_OVERHEATING", 0.82, ["Ngắt cầu dao ngay", "Tạo yêu cầu sửa chữa để kỹ thuật viên kiểm tra"], true);

        var data = await Data(await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg, "Ổ cắm có mùi khét"));

        Assert.True(data.GetProperty("needsTechnician").GetBoolean());
        Assert.Equal(2, Steps(data).Count);
        var id = data.GetProperty("id").GetGuid();
        var token = await Token(MaintenanceApiFactory.ResidentEmail);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/ai/diagnoses/{id}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.True((await Data(await _client.SendAsync(request))).GetProperty("needsTechnician").GetBoolean());
    }

    [Fact]
    public async Task AnUnavailableAiServiceStillGivesASafeFallback()
    {
        fx.Ai.Next = null;

        var response = await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var data = await Data(response);
        Assert.True(data.GetProperty("fallback").GetBoolean());
        Assert.True(data.GetProperty("needsTechnician").GetBoolean());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("faultLabel").ValueKind);
        Assert.Equal(3, Steps(data).Count);
    }

    [Fact]
    public async Task AnImageTheAiCannotReadIsRejectedWithAClearMessage()
    {
        var before = await Query(db => db.Set<AiDiagnosis>().CountAsync());
        fx.Ai.Unreadable = true;

        var response = await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg);
        fx.Ai.Unreadable = false;

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await Body(response);
        Assert.Equal("MSG03", body.GetProperty("code").GetString());
        Assert.Equal("image", body.GetProperty("field").GetString());
        Assert.Equal(before, await Query(db => db.Set<AiDiagnosis>().CountAsync()));
    }

    [Fact]
    public async Task ADiagnosisCanBeTurnedIntoAMaintenanceRequestOnce()
    {
        fx.Ai.Next = new AiDiagnosisResult("WATER_HEATER_LEAK", 0.88, ["Khóa van nước cấp"], true);
        var id = (await Data(await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg))).GetProperty("id").GetString();
        var token = await Token(MaintenanceApiFactory.ResidentEmail);
        var fields = new Dictionary<string, string?>
        {
            ["category"] = "Plumbing", ["title"] = "Bình nóng lạnh rò nước", ["description"] = "Theo chẩn đoán AI.", ["aiDiagnosisId"] = id,
        };

        var created = await _client.PostForm("/api/v1/maintenance/requests", token, fields);
        var again = await _client.PostForm("/api/v1/maintenance/requests", token, fields);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var requestId = (await Data(created)).GetProperty("id").GetGuid();
        var diagnosisId = Guid.Parse(id!);
        Assert.Equal(requestId, await Query(db => db.Set<AiDiagnosis>().Where(d => d.Id == diagnosisId).Select(d => d.RequestId).SingleAsync()));
    }

    [Theory]
    [InlineData(false, null, "MSG02", "image")]
    [InlineData(true, null, "MSG03", "image")]
    [InlineData(false, 501, "MSG03", "description")]
    public async Task InvalidInputIsRejectedAndNothingIsStored(bool textFile, int? noteLength, string code, string field)
    {
        fx.Ai.Next = new AiDiagnosisResult("X", 0.9, ["x"], false);
        var before = await Query(db => db.Set<AiDiagnosis>().CountAsync());
        var image = textFile ? "not an image"u8.ToArray() : noteLength is null ? null : Jpeg;

        var response = await Diagnose(MaintenanceApiFactory.ResidentEmail, image, noteLength is { } n ? new string('a', n) : null, "Máy lạnh");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await Body(response);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Equal(field, body.GetProperty("field").GetString());
        Assert.Equal(before, await Query(db => db.Set<AiDiagnosis>().CountAsync()));
    }

    [Fact]
    public async Task OnlyAResidentWithAnOccupiedRoomCanDiagnose()
    {
        var homeless = await fx.Base.CreateUserAsync(UserRoles.Resident);

        var owner = await Diagnose(MaintenanceApiFactory.OwnerEmail, Jpeg);
        var noRoom = await Diagnose(homeless, Jpeg);

        Assert.Equal(HttpStatusCode.Forbidden, owner.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, noRoom.StatusCode);
        Assert.Equal("ROOM_NOT_OCCUPIED", (await Body(noRoom)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task TheDiagnosisImageIsOnlyShownToTheResidentAndTheOwner()
    {
        fx.Ai.Next = new AiDiagnosisResult("AC_NOT_COOLING", 0.9, ["Vệ sinh lưới lọc"], false);
        var id = (await Data(await Diagnose(MaintenanceApiFactory.ResidentEmail, Jpeg))).GetProperty("id").GetGuid();

        async Task<HttpResponseMessage> Image(string email)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/ai/diagnoses/{id}/image");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Token(email));
            return await _client.SendAsync(request);
        }

        var mine = await Image(MaintenanceApiFactory.ResidentEmail);
        var owner = await Image(MaintenanceApiFactory.OwnerEmail);
        var other = await Image(MaintenanceApiFactory.Resident2Email);

        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        Assert.Equal("image/jpeg", mine.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Jpeg, await mine.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.OK, owner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
    }
}
