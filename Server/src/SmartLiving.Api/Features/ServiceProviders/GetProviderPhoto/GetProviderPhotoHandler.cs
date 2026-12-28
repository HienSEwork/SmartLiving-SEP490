using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>A business photo streamed to a signed-in user. The caller disposes <see cref="Content"/>.</summary>
public sealed record ProviderPhotoFile(Stream Content, string ContentType);

public sealed class GetProviderPhotoHandler(IGenericRepository<ProviderPhoto> photos, IServiceProviderRepository providers, IFileStorage fileStorage)
{
    public async Task<ProviderPhotoFile> HandleAsync(Guid userId, string role, Guid photoId, CancellationToken cancellationToken)
    {
        var photo = await photos.GetByIdAsync(photoId, cancellationToken) ?? throw ServiceProviderRules.NotFound();
        var provider = await providers.GetByIdAsync(photo.ProviderId, cancellationToken) ?? throw ServiceProviderRules.NotFound();
        if (provider.Status != ProviderStatus.Approved && role != AppRoles.Admin && provider.UserId != userId)
            throw ServiceProviderRules.NotFound();
        var content = await fileStorage.OpenReadAsync(photo.FileUrl, cancellationToken) ?? throw ServiceProviderRules.NotFound();
        return new ProviderPhotoFile(content, photo.ContentType);
    }
}
