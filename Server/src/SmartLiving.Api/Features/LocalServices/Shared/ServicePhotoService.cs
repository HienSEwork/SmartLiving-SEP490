using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Photos of a listing: which ones belong to it, and who may see them.</summary>
public sealed class ServicePhotoService(
    IGenericRepository<ServicePhoto> photos, ILocalServiceRepository services, IServiceProviderRepository providers)
{
    public const int MaxPhotos = 5;
    public const long MaxBytes = 5 * 1024 * 1024;

    public async Task<IReadOnlyList<ServicePhoto>> ListAsync(Guid serviceId, CancellationToken cancellationToken) =>
        (await photos.FindAsync(p => p.ServiceId == serviceId, cancellationToken)).OrderBy(p => p.SortOrder).ToList();

    /// <summary>Makes <paramref name="photoIds"/> the photos of the listing, in that order; null keeps the current ones. Committed by the caller.</summary>
    public async Task ApplyAsync(LocalService service, IReadOnlyList<Guid>? photoIds, DateTime now, CancellationToken cancellationToken)
    {
        if (photoIds is null) return;
        if (photoIds.Count > MaxPhotos || photoIds.Distinct().Count() != photoIds.Count)
            throw LocalServiceRules.Invalid("photoIds", $"Mỗi dịch vụ có tối đa {MaxPhotos} ảnh, không trùng nhau.");
        var current = await ListAsync(service.Id, cancellationToken);
        if (current.Select(p => p.Id).SequenceEqual(photoIds)) return;
        for (var i = 0; i < photoIds.Count; i++)
        {
            var photo = await photos.GetByIdAsync(photoIds[i], cancellationToken);
            if (photo is null || photo.ProviderId != service.ProviderId || (photo.ServiceId is { } owner && owner != service.Id))
                throw LocalServiceRules.Invalid("photoIds", "Có ảnh không hợp lệ. Hãy chọn lại ảnh của dịch vụ.");
            photo.Attach(service.Id, i);
        }
        foreach (var old in current.Where(p => !photoIds.Contains(p.Id)))
            if (await photos.GetByIdAsync(old.Id, cancellationToken) is { } tracked) photos.Remove(tracked);
        service.PhotosChanged(now);
    }

    public async Task EnsureHasPhotoAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        if (!await photos.AnyAsync(p => p.ServiceId == serviceId, cancellationToken))
            throw LocalServiceRules.Invalid("photoIds", "Cần ít nhất 1 ảnh của dịch vụ trước khi gửi duyệt.");
    }

    /// <summary>Published listings are visible to every signed-in user, the rest only to their provider and administrators.</summary>
    public async Task<bool> CanSeeAsync(Guid providerId, Guid? serviceId, Guid userId, string role, CancellationToken cancellationToken)
    {
        if (role == AppRoles.Admin) return true;
        var provider = await providers.GetByIdAsync(providerId, cancellationToken);
        if (provider is null) return false;
        if (provider.UserId == userId) return true;
        if (serviceId is null || provider.Status != ProviderStatus.Approved) return false;
        var service = await services.GetByIdAsync(serviceId.Value, cancellationToken);
        return service is { IsActive: true, PublishStatus: PublishStatus.Published };
    }
}
