using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Api.Features.Discovery;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Maps;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Discovery;

public sealed class AddressSearchTests
{
    private const string AddressJson = """[{"osm_type":"node","osm_id":42,"display_name":"Xuân Khánh, Cần Thơ","lat":"10.0305","lon":"105.7679"}]""";
    private static IConfiguration Config(Dictionary<string, string?>? values = null) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Maps:AddressSearch:Provider"] = "Nominatim" }).AddInMemoryCollection(values ?? []).Build();

    [Fact]
    public async Task AdapterEncodesQueriesIdentifiesAppAndCachesSuccessfulResults()
    {
        using var http = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent(AddressJson, Encoding.UTF8, "application/json") });
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(), TimeProvider.System);
        var first = await adapter.SearchAsync("Xuân Khánh & Cần Thơ", CancellationToken.None);
        var repeated = await adapter.SearchAsync("xuân khánh & cần thơ", CancellationToken.None);
        Assert.True(first.Available); Assert.Single(first.Addresses); Assert.Equal(first.Addresses, repeated.Addresses);
        Assert.Single(http.Requests); Assert.Contains("q=Xu%C3%A2n", http.Requests[0].Url, StringComparison.Ordinal);
        Assert.Contains("%26", http.Requests[0].Url, StringComparison.Ordinal);
        Assert.Contains("countrycodes=vn", http.Requests[0].Url, StringComparison.Ordinal);
        Assert.Contains("SmartLiving", http.Requests[0].Agent, StringComparison.Ordinal);
        Assert.Equal(10.0305, first.Addresses[0].Latitude, 5);
    }

    [Fact]
    public async Task PhotonUsesOsmAddressesAndRejectsMalformedOrForeignPoints()
    {
        const string json = """{"features":[{"properties":{"countrycode":"VN","osm_type":"N","osm_id":1,"name":"Xuân Khánh","city":"Cần Thơ"},"geometry":{"coordinates":[105.7679,10.0305]}},{"properties":{"countrycode":"DE","osm_id":2,"name":"Foreign"},"geometry":{"coordinates":[13,52]}},{"properties":{"countrycode":"VN","osm_id":3,"name":"Broken"},"geometry":{"coordinates":["bad",10]}}]}""";
        using var http = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent(json) });
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(new() { ["Maps:AddressSearch:Provider"] = "Photon" }), TimeProvider.System);
        var response = await adapter.SearchAsync("Xuân Khánh", CancellationToken.None);
        Assert.True(response.Available); var place = Assert.Single(response.Addresses);
        Assert.Equal("Xuân Khánh, Cần Thơ", place.Label); Assert.Equal(10.0305, place.Latitude, 5); Assert.Equal(105.7679, place.Longitude, 5);
        Assert.StartsWith("https://photon.komoot.io/api/?", http.Requests[0].Url, StringComparison.Ordinal);
        Assert.Contains("countrycode=VN", http.Requests[0].Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnexpectedPhotonResponseShapeIsReportedAsUnavailable()
    {
        using var http = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent("[]") });
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(new() { ["Maps:AddressSearch:Provider"] = "Photon" }), TimeProvider.System);
        var result = await adapter.SearchAsync("Cần Thơ", CancellationToken.None);
        Assert.False(result.Available); Assert.Empty(result.Addresses);
    }

    [Fact]
    public async Task PublicProviderRequestsAreSerializedAcrossDifferentQueries()
    {
        using var http = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent("[]") });
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(), TimeProvider.System);
        await Task.WhenAll(adapter.SearchAsync("Cần Thơ", CancellationToken.None), adapter.SearchAsync("Hà Nội", CancellationToken.None));
        Assert.Equal(2, http.Requests.Count);
        Assert.True(http.Requests[1].At - http.Requests[0].At >= TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(403)]
    public async Task UpstreamFailuresHaveCooldownAndNoInventedAddresses(int status)
    {
        using var http = new StubHttp(_ => new((HttpStatusCode)status));
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(), TimeProvider.System);
        Assert.False((await adapter.SearchAsync("Cần Thơ", CancellationToken.None)).Available);
        var next = await adapter.SearchAsync("Hà Nội", CancellationToken.None);
        Assert.False(next.Available); Assert.Empty(next.Addresses); Assert.Single(http.Requests);
    }

    [Fact]
    public async Task InvalidCoordinatesAreDiscardedAndMalformedJsonIsUnavailable()
    {
        using var http = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent("""[{"display_name":"bad","lat":"999","lon":"105"},{"display_name":"bad","lat":"NaN","lon":"105"}]""") });
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(), TimeProvider.System);
        Assert.Empty((await adapter.SearchAsync("Bad address", CancellationToken.None)).Addresses);
        using var malformed = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent("not-json") });
        using var other = new OpenStreetMapAddressSearchClient(new StubFactory(malformed), Config(), TimeProvider.System);
        Assert.False((await other.SearchAsync("Address", CancellationToken.None)).Available);
    }

    [Fact]
    public async Task ProviderCanBeDisabledOrChangedWithoutSourceEdits()
    {
        using var http = new StubHttp(_ => new(HttpStatusCode.OK) { Content = new StringContent("[]") });
        using var disabled = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(new() { ["Maps:AddressSearch:Enabled"] = "false" }), TimeProvider.System);
        Assert.False((await disabled.SearchAsync("Cần Thơ", CancellationToken.None)).Available); Assert.Empty(http.Requests);
        using var configured = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(new() { ["Maps:AddressSearch:BaseUrl"] = "https://geocoder.example.test/" }), TimeProvider.System);
        Assert.True((await configured.SearchAsync("Cần Thơ", CancellationToken.None)).Available);
        Assert.StartsWith("https://geocoder.example.test/search?", http.Requests[0].Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CancellationDoesNotBecomeAnEmptySuccessfulSearch()
    {
        using var http = new StubHttp(_ => new(HttpStatusCode.OK));
        using var adapter = new OpenStreetMapAddressSearchClient(new StubFactory(http), Config(), TimeProvider.System);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => adapter.SearchAsync("Cần Thơ", cancelled.Token));
        Assert.Empty(http.Requests);
    }

    [Fact]
    public async Task HandlerValidatesAndNormalizesBeforeCallingProvider()
    {
        var provider = new StubAddresses(); var handler = new SearchAddressesHandler(provider);
        foreach (var query in new[] { null, " ", "ab", new string('a', 181) })
            await Assert.ThrowsAsync<BusinessException>(() => handler.HandleAsync(query, CancellationToken.None));
        Assert.Null(provider.Query);
        await handler.HandleAsync("  Xuân   Khánh, Cần Thơ  ", CancellationToken.None);
        Assert.Equal("Xuân Khánh, Cần Thơ", provider.Query);
    }

    [Fact]
    public async Task EndpointEnforcesRolesValidationAndUnavailableStatusWithoutExternalNetwork()
    {
        using var baseFactory = new AuthApiFactory(); var provider = new StubAddresses();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => {
            services.RemoveAll<IAddressSearchClient>(); services.AddSingleton<IAddressSearchClient>(provider);
        }));
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Get("/api/v1/discovery/addresses?query=CanTho")).StatusCode);
        foreach (var email in new[] { "resident", "demo", "admin", "provider", "technician" })
        {
            var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = email + "@smartliving.local", password = DatabaseInitializer.DemoPassword });
            var envelope = await login.Content.ReadFromJsonAsync<JsonElement>();
            var token = envelope.GetProperty("data").GetProperty("accessToken").GetString();
            var response = await client.Get("/api/v1/discovery/addresses?query=CanTho", token);
            if (email is "provider" or "technician") { Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); continue; }
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Xuân Khánh, Cần Thơ", payload.GetProperty("data")[0].GetProperty("label").GetString());
            Assert.Equal(HttpStatusCode.BadRequest, (await client.Get("/api/v1/discovery/addresses?query=a", token)).StatusCode);
            provider.Available = false;
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.Get("/api/v1/discovery/addresses?query=CanTho", token)).StatusCode);
            provider.Available = true;
        }
    }

    private sealed class StubAddresses : IAddressSearchClient
    {
        public string? Query { get; private set; }
        public bool Available { get; set; } = true;
        public Task<MapAddressSearchResult> SearchAsync(string query, CancellationToken cancellationToken)
        {
            Query = query;
            return Task.FromResult(new MapAddressSearchResult(Available, Available ? [new("node:42", "Xuân Khánh, Cần Thơ", 10.0305, 105.7679)] : []));
        }
    }
    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
    private sealed class StubHttp(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(string Url, string Agent, TimeSpan At)> Requests { get; } = [];
        private readonly Stopwatch timer = Stopwatch.StartNew();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.AbsoluteUri, request.Headers.UserAgent.ToString(), timer.Elapsed));
            return Task.FromResult(respond(request));
        }
    }
}

