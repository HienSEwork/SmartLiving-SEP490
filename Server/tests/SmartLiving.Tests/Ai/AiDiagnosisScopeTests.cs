using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartLiving.Infrastructure.Ai;
using SmartLiving.Tests.Maintenance;
using Xunit;

namespace SmartLiving.Tests.Ai;

public sealed class AiDiagnosisScopeTests(AiApiFixture fx) : IClassFixture<AiApiFixture>
{
    private readonly HttpClient _client = fx.App.CreateClient();

    private async Task<string> Token(string email)
    {
        await fx.Base.SeedAsync();
        return await fx.Base.TokenAsync(_client, email);
    }

    private async Task<Guid> Diagnose(string email)
    {
        fx.Ai.Next = new AiDiagnosisResult("AC_NOT_COOLING", 0.9, ["Vệ sinh lưới lọc"], false);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "image", "ac.jpg");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/ai/diagnoses") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Token(email));
        var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();
    }

    private async Task<HttpResponseMessage> Get(string path, string email)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Token(email));
        return await _client.SendAsync(request);
    }

    private async Task<List<Guid>> List(string email)
    {
        var body = await (await Get("/api/v1/ai/diagnoses", email)).Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("data").EnumerateArray().Select(d => d.GetProperty("id").GetGuid()).ToList();
    }

    [Fact]
    public async Task EachUserSeesOnlyTheDiagnosesInTheirScope()
    {
        var mine = await Diagnose(MaintenanceApiFactory.ResidentEmail);
        var theirs = await Diagnose(MaintenanceApiFactory.Resident2Email);

        var resident = await List(MaintenanceApiFactory.ResidentEmail);
        var owner = await List(MaintenanceApiFactory.OwnerEmail);
        var otherOwner = await List(MaintenanceApiFactory.OtherOwnerEmail);

        Assert.Contains(mine, resident);
        Assert.DoesNotContain(theirs, resident);
        Assert.Contains(mine, owner);
        Assert.Contains(theirs, owner);
        Assert.Empty(otherOwner);
    }

    [Fact]
    public async Task ADiagnosisOutsideTheScopeIsNotFound()
    {
        var mine = await Diagnose(MaintenanceApiFactory.ResidentEmail);
        var path = $"/api/v1/ai/diagnoses/{mine}";

        Assert.Equal(HttpStatusCode.OK, (await Get(path, MaintenanceApiFactory.ResidentEmail)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Get(path, MaintenanceApiFactory.OwnerEmail)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get(path, MaintenanceApiFactory.Resident2Email)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get(path, MaintenanceApiFactory.OtherOwnerEmail)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/ai/diagnoses/{Guid.NewGuid()}", MaintenanceApiFactory.ResidentEmail)).StatusCode);
    }
}
