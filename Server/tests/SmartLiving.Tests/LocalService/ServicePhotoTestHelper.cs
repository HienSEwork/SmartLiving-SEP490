using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Tests.LocalServices;

/// <summary>A service needs a photo before it is submitted; tests that are not about photos add one directly.</summary>
public static class ServicePhotoTestHelper
{
    public static async Task EnsureAsync(IServiceProvider services, Guid serviceId)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>();
        var service = await db.LocalServices.FindAsync(serviceId);
        if (service is null || db.ServicePhotos.Any(p => p.ServiceId == serviceId)) return;
        var photo = new ServicePhoto(Guid.NewGuid(), service.ProviderId, "private/test-service.png", "image/png", DateTime.UtcNow);
        photo.Attach(serviceId, 0);
        db.ServicePhotos.Add(photo);
        await db.SaveChangesAsync();
    }

    /// <summary>The service id when <paramref name="path"/> submits a listing.</summary>
    public static Guid? SubmittedService(HttpMethod method, string path) =>
        method == HttpMethod.Post && path.Split('/') is ["local-services", var id, "submit"] && Guid.TryParse(id, out var parsed) ? parsed : null;
}
