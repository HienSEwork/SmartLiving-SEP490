using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Api.Features.ServiceProviders;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Maps;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.ServiceProvider;

public sealed class ProviderAddressSearchTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("ab")]
    public async Task InvalidQueriesNeverReachTheGeocoder(string? query)
    {
        var source = new StubAddresses();
        await Assert.ThrowsAsync<BusinessException>(() => new SearchProviderAddressesHandler(source).HandleAsync(query, CancellationToken.None));
        Assert.Null(source.Query);
    }

    [Fact]
    public async Task HandlerNormalizesQueryPreservesPointAndForwardsCancellation()
    {
        var source = new StubAddresses(); var handler = new SearchProviderAddressesHandler(source);
        await Assert.ThrowsAsync<BusinessException>(() => handler.HandleAsync(new string('a', 181), CancellationToken.None));
        using var cancellation = new CancellationTokenSource();
        var outcome = await handler.HandleAsync("  Xuân   Khánh, Cần Thơ  ", cancellation.Token);
        Assert.Equal("Xuân Khánh, Cần Thơ", source.Query); Assert.Equal(cancellation.Token, source.Token);
        var point = Assert.Single(outcome.Addresses);
        Assert.Equal(10.030512345, point.Latitude, 9); Assert.Equal(105.767912345, point.Longitude, 9);
        source.Available = false;
        Assert.False((await handler.HandleAsync("Cần Thơ", cancellation.Token)).Available);
    }

    [Theory]
    [InlineData("provider", HttpStatusCode.OK)]
    [InlineData("admin", HttpStatusCode.OK)]
    [InlineData("demo", HttpStatusCode.Forbidden)]
    [InlineData("resident", HttpStatusCode.Forbidden)]
    [InlineData("technician", HttpStatusCode.Forbidden)]
    public async Task AddressEndpointHasItsOwnProviderRoleBoundary(string actor, HttpStatusCode expected)
    {
        using var original = new AuthApiFactory(); var source = new StubAddresses();
        using var factory = original.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => {
            services.RemoveAll<IAddressSearchClient>(); services.AddSingleton<IAddressSearchClient>(source);
        }));
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Get("/api/v1/providers/addresses?query=CanTho")).StatusCode);
        var token = await Login(client, actor);
        using var response = await client.Get("/api/v1/providers/addresses?query=Xuan%20Khanh", token);
        Assert.Equal(expected, response.StatusCode);
        if (expected != HttpStatusCode.OK) { Assert.Null(source.Query); return; }
        Assert.Equal("Xuan Khanh", source.Query);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Xuân Khánh, Cần Thơ", json.GetProperty("data")[0].GetProperty("label").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.Get("/api/v1/providers/addresses?query=a", token)).StatusCode);
        source.Available = false;
        using var failed = await client.Get("/api/v1/providers/addresses?query=CanTho", token);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        Assert.Contains("chọn điểm trên bản đồ", await failed.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RoundedMapPointUsesExistingProfileSaveAndReviewWorkflow()
    {
        using var original = new AuthApiFactory();
        using var factory = original.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => {
            services.RemoveAll<IAddressSearchClient>(); services.AddSingleton<IAddressSearchClient>(new StubAddresses());
        }));
        using var client = factory.CreateClient(); var token = await Login(client, "provider");
        var addressJson = await (await client.Get("/api/v1/providers/addresses?query=CanTho", token)).Content.ReadFromJsonAsync<JsonElement>();
        var address = addressJson.GetProperty("data")[0];
        var latitude = decimal.Round(address.GetProperty("latitude").GetDecimal(), 6);
        var longitude = decimal.Round(address.GetProperty("longitude").GetDecimal(), 6);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/providers/me") {
            Content = JsonContent.Create(new { businessName = "Map test provider", phone = "0901234567", address = "48 Đường 3/2, Cần Thơ", latitude, longitude, description = "Map test", operatingHours = "08:00–20:00" })
        };
        request.Headers.Authorization = new("Bearer", token);
        using var saved = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        var profile = (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(latitude, profile.GetProperty("latitude").GetDecimal()); Assert.Equal(longitude, profile.GetProperty("longitude").GetDecimal());
        Assert.Equal("Draft", profile.GetProperty("status").GetString());
        using var submit = new HttpRequestMessage(HttpMethod.Post, "/api/v1/providers/me/submit");
        submit.Headers.Authorization = new("Bearer", token);
        using var submitted = await client.SendAsync(submit);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        var pending = (await submitted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("Pending", pending.GetProperty("status").GetString());
    }

    [Fact]
    public async Task SubmissionRejectsPinFarFromTheTypedAddressOrAnUnknownAddress()
    {
        // The stub places every address at Xuân Khánh (10.0305, 105.7679).
        using var original = new AuthApiFactory(); var source = new StubAddresses();
        using var factory = original.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => {
            services.RemoveAll<IAddressSearchClient>(); services.AddSingleton<IAddressSearchClient>(source);
        }));
        using var client = factory.CreateClient(); var token = await Login(client, "provider");
        async Task<HttpStatusCode> Send(HttpMethod method, string path, object? body = null)
        {
            using var request = new HttpRequestMessage(method, "/api/v1/" + path) { Content = body is null ? null : JsonContent.Create(body) };
            request.Headers.Authorization = new("Bearer", token);
            using var response = await client.SendAsync(request);
            return response.StatusCode;
        }
        object Profile(decimal latitude) => new { businessName = "Pin check", phone = "0912345678", address = "Xuân Khánh, Cần Thơ", latitude, longitude = 105.767912m };
        // About 19 km north of the address.
        Assert.Equal(HttpStatusCode.Created, await Send(HttpMethod.Post, "providers/me", Profile(10.2m)));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Post, "providers/me/submit"));
        // The address cannot be found at all.
        Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Put, "providers/me", Profile(10.030512m)));
        source.Empty = true;
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Post, "providers/me/submit"));
        // When the map service is down the submission is not blocked.
        source.Empty = false; source.Available = false;
        Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Post, "providers/me/submit"));
    }

    [Fact]
    public async Task SubmissionAcceptsPinAtTheTypedAddress()
    {
        using var original = new AuthApiFactory(); var source = new StubAddresses();
        using var factory = original.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => {
            services.RemoveAll<IAddressSearchClient>(); services.AddSingleton<IAddressSearchClient>(source);
        }));
        using var client = factory.CreateClient(); var token = await Login(client, "provider");
        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/providers/me") { Content = JsonContent.Create(new {
            businessName = "Pin check", phone = "0912345679", address = "Xuân Khánh, Cần Thơ", latitude = 10.031m, longitude = 105.768m }) };
        create.Headers.Authorization = new("Bearer", token);
        Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(create)).StatusCode);
        using var submit = new HttpRequestMessage(HttpMethod.Post, "/api/v1/providers/me/submit");
        submit.Headers.Authorization = new("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(submit)).StatusCode);
        Assert.Equal("Xuân Khánh, Cần Thơ", source.Query);
    }

    private static async Task<string> Login(HttpClient client, string actor)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = actor + "@smartliving.local", password = DatabaseInitializer.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    private sealed class StubAddresses : IAddressSearchClient
    {
        public string? Query { get; private set; }
        public CancellationToken Token { get; private set; }
        public bool Available { get; set; } = true;
        public bool Empty { get; set; }
        public Task<MapAddressSearchResult> SearchAsync(string query, CancellationToken cancellationToken)
        {
            Query = query; Token = cancellationToken;
            return Task.FromResult(new MapAddressSearchResult(Available, Available && !Empty ? [new("node:42", "Xuân Khánh, Cần Thơ", 10.030512345, 105.767912345)] : []));
        }
    }
}
