using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>A service photo streamed to a signed-in user. The caller disposes <see cref="Content"/>.</summary>
public sealed record ServicePhotoFile(Stream Content, string ContentType);

public sealed class GetServicePhotoHandler(IGenericRepository<ServicePhoto> photos, ServicePhotoService access, IFileStorage fileStorage)
{
    public async Task<ServicePhotoFile> HandleAsync(Guid userId, string role, Guid photoId, CancellationToken cancellationToken)
    {
        var photo = await photos.GetByIdAsync(photoId, cancellationToken) ?? throw BusinessException.NotFound("service photo");
        if (!await access.CanSeeAsync(photo.ProviderId, photo.ServiceId, userId, role, cancellationToken)) throw BusinessException.NotFound("service photo");
        var content = await fileStorage.OpenReadAsync(photo.FileUrl, cancellationToken) ?? throw BusinessException.NotFound("service photo");
        return new ServicePhotoFile(content, photo.ContentType);
    }
}
