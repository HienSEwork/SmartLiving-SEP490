using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Sets the photos of one kind for the provider's own draft or rejected profile; new photos replace the old ones of that kind.</summary>
public sealed class UploadProviderPhotosHandler(
    ServiceProviderAccessService access,
    IGenericRepository<ProviderPhoto> photos,
    IFileStorage fileStorage,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<ProviderPhotoResponse>> HandleAsync(Guid userId, string? kind, IReadOnlyList<ProviderPhotoUpload> uploads, CancellationToken cancellationToken)
    {
        if (!ProviderPhotoRules.IsKind(kind))
            throw ServiceProviderRules.Invalid("kind", "Loại ảnh chỉ là Storefront (mặt tiền) hoặc Closeup (cận cảnh).");
        var max = ProviderPhotoRules.Max(kind!);
        if (uploads.Count == 0 || uploads.Count > max)
            throw ServiceProviderRules.Invalid("images", $"Mỗi loại ảnh cần từ 1 đến {max} ảnh.");
        foreach (var upload in uploads)
        {
            if (upload.Length is <= 0 or > ProviderPhotoRules.MaxBytes)
                throw ServiceProviderRules.Invalid("images", $"Mỗi ảnh tối đa {ProviderPhotoRules.MaxBytes / 1024 / 1024} MB.");
            if (upload.DetectedType is null)
                throw ServiceProviderRules.Invalid("images", "Chỉ nhận ảnh JPEG, PNG hoặc WebP. Hệ thống kiểm tra nội dung tệp, đổi đuôi tệp không có tác dụng.");
        }
        var provider = await access.GetMineAsync(userId, cancellationToken);
        if (provider.Status is not (ProviderStatus.Draft or ProviderStatus.Rejected))
            throw ServiceProviderRules.Conflict("Chỉ hồ sơ nháp hoặc bị từ chối mới được đổi ảnh.");

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var old in await photos.FindAsync(p => p.ProviderId == provider.Id && p.Kind == kind, cancellationToken))
            if (await photos.GetByIdAsync(old.Id, cancellationToken) is { } tracked) photos.Remove(tracked);
        foreach (var upload in uploads)
        {
            var type = upload.DetectedType!;
            var path = await fileStorage.StorePrivateAsync(upload.Content, "photo" + ProviderImageSignature.Extension(type), type, cancellationToken);
            await photos.AddAsync(new ProviderPhoto(Guid.NewGuid(), provider.Id, kind!, path, type, now), cancellationToken);
        }
        // New photos count as the correction a rejected profile needs before it can be sent again.
        provider.Touch(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (await photos.FindAsync(p => p.ProviderId == provider.Id, cancellationToken))
            .OrderBy(p => p.Kind == ProviderPhotoKind.Storefront ? 0 : 1).ThenBy(p => p.CreatedAt).Select(p => new ProviderPhotoResponse(p.Id, p.Kind, p.CreatedAt)).ToList();
    }
}
