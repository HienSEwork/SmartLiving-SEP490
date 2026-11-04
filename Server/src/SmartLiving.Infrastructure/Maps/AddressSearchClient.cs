using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace SmartLiving.Infrastructure.Maps;

public sealed record MapAddress(string Id, string Label, double Latitude, double Longitude);
public sealed record MapAddressSearchResult(bool Available, IReadOnlyList<MapAddress> Addresses);

public interface IAddressSearchClient
{
    Task<MapAddressSearchResult> SearchAsync(string query, CancellationToken cancellationToken);
}

/// <summary>
/// Explicit address lookup for the single-instance demo, never autocomplete. The singleton serializes
/// ALL users, spaces upstream requests, and caches successful lookups. Multi-instance deployments
/// need a shared limiter or a provider whose capacity matches that deployment.
/// </summary>
public sealed class OpenStreetMapAddressSearchClient(IHttpClientFactory clients, IConfiguration configuration, TimeProvider clock)
    : IAddressSearchClient, IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, (DateTimeOffset At, IReadOnlyList<MapAddress> Items)> cache = new(StringComparer.OrdinalIgnoreCase);
    private DateTimeOffset nextRequest;
    private DateTimeOffset unavailableUntil;

    public async Task<MapAddressSearchResult> SearchAsync(string query, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Maps:AddressSearch:Enabled", true)) return new(false, []);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow();
            if (cache.TryGetValue(query, out var saved) && now - saved.At < TimeSpan.FromHours(24))
                return new(true, saved.Items);
            if (now < unavailableUntil) return new(false, []);
            var wait = nextRequest - now;
            if (wait > TimeSpan.Zero) await Task.Delay(wait, cancellationToken);
            nextRequest = clock.GetUtcNow().AddMilliseconds(1100);

            var photon = string.Equals(configuration["Maps:AddressSearch:Provider"] ?? "Photon", "Photon", StringComparison.OrdinalIgnoreCase);
            var baseUrl = configuration["Maps:AddressSearch:BaseUrl"] ?? (photon ? "https://photon.komoot.io/" : "https://nominatim.openstreetmap.org/");
            if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps)
                return new(false, []);
            var path = photon ? "api/?limit=5&countrycode=VN&q=" : "search?format=jsonv2&limit=5&countrycodes=vn&accept-language=vi&addressdetails=0&q=";
            var uri = new Uri(origin, path + Uri.EscapeDataString(query));
            using var client = clients.CreateClient(nameof(OpenStreetMapAddressSearchClient));
            client.DefaultRequestHeaders.UserAgent.ParseAdd(configuration["Maps:AddressSearch:UserAgent"] ?? "SmartLiving-SEP490/1.0");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            try
            {
                using var response = await client.GetAsync(uri, timeout.Token);
                if (!response.IsSuccessStatusCode)
                {
                    // Respect rate-limit/outage responses; do not automatically retry upstream.
                    unavailableUntil = clock.GetUtcNow().AddMinutes(1);
                    return new(false, []);
                }
                IReadOnlyList<MapAddress> items;
                if (photon)
                {
                    var payload = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: timeout.Token);
                    items = ParsePhoton(payload);
                }
                else
                {
                    var rows = await response.Content.ReadFromJsonAsync<AddressRow[]>(cancellationToken: timeout.Token);
                    items = (rows ?? []).Where(row => !string.IsNullOrWhiteSpace(row.Label)
                    && double.TryParse(row.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) && double.IsFinite(lat) && lat is >= -90 and <= 90
                    && double.TryParse(row.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon) && double.IsFinite(lon) && lon is >= -180 and <= 180)
                    .Take(5).Select(row => new MapAddress($"{row.Type}:{row.Id}", row.Label!,
                        double.Parse(row.Latitude!, CultureInfo.InvariantCulture), double.Parse(row.Longitude!, CultureInfo.InvariantCulture))).ToArray();
                }
                if (cache.Count >= 256) cache.Clear();
                cache[query] = (clock.GetUtcNow(), items);
                return new(true, items);
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException
                || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                unavailableUntil = clock.GetUtcNow().AddSeconds(15);
                return new(false, []);
            }
        }
        finally { gate.Release(); }
    }

    public void Dispose() => gate.Dispose();

    private static List<MapAddress> ParsePhoton(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Array)
            throw new JsonException("Invalid geocoder response");
        var results = new List<MapAddress>();
        foreach (var feature in features.EnumerateArray())
        {
            if (feature.ValueKind != JsonValueKind.Object || !feature.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object
                || !feature.TryGetProperty("geometry", out var geometry) || geometry.ValueKind != JsonValueKind.Object
                || !geometry.TryGetProperty("coordinates", out var coordinates) || coordinates.ValueKind != JsonValueKind.Array
                || coordinates.GetArrayLength() != 2 || coordinates[0].ValueKind != JsonValueKind.Number || coordinates[1].ValueKind != JsonValueKind.Number
                || !coordinates[0].TryGetDouble(out var lon) || !coordinates[1].TryGetDouble(out var lat)
                || !double.IsFinite(lat) || lat is < -90 or > 90 || !double.IsFinite(lon) || lon is < -180 or > 180) continue;
            string? Text(string name) => properties.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            if (!string.Equals(Text("countrycode"), "VN", StringComparison.OrdinalIgnoreCase)) continue;
            var label = string.Join(", ", new[] { Text("name"), Text("housenumber"), Text("street"), Text("district"), Text("city"), Text("state"), Text("country") }
                .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase));
            if (label.Length == 0 || !properties.TryGetProperty("osm_id", out var id) || id.ValueKind != JsonValueKind.Number) continue;
            results.Add(new MapAddress($"{Text("osm_type")}:{id.GetRawText()}", label, lat, lon));
            if (results.Count == 5) break;
        }
        return results;
    }

    private sealed record AddressRow(
        [property: JsonPropertyName("osm_type")] string? Type,
        [property: JsonPropertyName("osm_id")] long Id,
        [property: JsonPropertyName("display_name")] string? Label,
        [property: JsonPropertyName("lat")] string? Latitude,
        [property: JsonPropertyName("lon")] string? Longitude);
}
