using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Stores photos for the signed-in provider; they join a service when it is saved with their ids.</summary>
public sealed class UploadServicePhotosHandler(LocalServiceAccessService access, IGenericRepository<ServicePhoto> photos,
    IFileStorage fileStorage, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<IReadOnlyList<ServicePhotoResponse>> HandleAsync(Guid userId, IReadOnlyList<ServicePhotoUpload> uploads, CancellationToken cancellationToken)
    {
        if (uploads.Count is 0 or > ServicePhotoService.MaxPhotos)
            throw LocalServiceRules.Invalid("images", $"Chọn từ 1 đến {ServicePhotoService.MaxPhotos} ảnh.");
        foreach (var upload in uploads)
        {
            if (upload.Length is <= 0 or > ServicePhotoService.MaxBytes)
                throw LocalServiceRules.Invalid("images", $"Mỗi ảnh tối đa {ServicePhotoService.MaxBytes / 1024 / 1024} MB.");
            if (upload.DetectedType is null)
                throw LocalServiceRules.Invalid("images", "Chỉ nhận ảnh JPEG, PNG hoặc WebP. Hệ thống kiểm tra nội dung tệp, đổi đuôi tệp không có tác dụng.");
        }
        var provider = await access.GetOwnProviderAsync(userId, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var saved = new List<ServicePhotoResponse>();
        foreach (var upload in uploads)
        {
            var type = upload.DetectedType!;
            var path = await fileStorage.StorePrivateAsync(upload.Content, "service" + ServicePhotoSignature.Extension(type), type, cancellationToken);
            var photo = new ServicePhoto(Guid.NewGuid(), provider.Id, path, type, now);
            await photos.AddAsync(photo, cancellationToken);
            saved.Add(new ServicePhotoResponse(photo.Id));
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved;
    }
}
