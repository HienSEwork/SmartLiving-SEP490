using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Auth;

namespace SmartLiving.Tests.ServiceProvider;

/// <summary>A profile needs a shop-front photo and two close-ups before it is submitted; tests that are not about photos add them directly.</summary>
public static class ProviderPhotoTestHelper
{
    public static async Task EnsureAsync(IServiceProvider services, HttpClient client, string? token)
    {
        if (token is null) return;
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/providers/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode) return;
        var data = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        if (data.ValueKind != JsonValueKind.Object) return;
        var providerId = data.GetProperty("id").GetGuid();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        if (db.ProviderPhotos.Any(p => p.ProviderId == providerId)) return;
        var now = DateTime.UtcNow;
        db.ProviderPhotos.Add(new ProviderPhoto(Guid.NewGuid(), providerId, ProviderPhotoKind.Storefront, "private/test-front.png", "image/png", now));
        db.ProviderPhotos.Add(new ProviderPhoto(Guid.NewGuid(), providerId, ProviderPhotoKind.Closeup, "private/test-close-1.png", "image/png", now));
        db.ProviderPhotos.Add(new ProviderPhoto(Guid.NewGuid(), providerId, ProviderPhotoKind.Closeup, "private/test-close-2.png", "image/png", now));
        await db.SaveChangesAsync();
    }
}
