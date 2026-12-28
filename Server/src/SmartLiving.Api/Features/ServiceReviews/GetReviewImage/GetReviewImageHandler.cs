using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>A review photo streamed to a signed-in user. The caller disposes <see cref="Content"/>.</summary>
public sealed record ReviewImageFile(Stream Content, string ContentType);

public sealed class GetReviewImageHandler(
    IGenericRepository<ServiceReviewImage> images,
    IGenericRepository<ServiceReview> reviews,
    ILocalServiceRepository localServices,
    IServiceProviderRepository providers,
    IFileStorage fileStorage)
{
    public async Task<ReviewImageFile> HandleAsync(Guid userId, string role, Guid imageId, CancellationToken cancellationToken)
    {
        var image = await images.GetByIdAsync(imageId, cancellationToken) ?? throw ServiceReviewRules.NotFound("ảnh");
        var review = await reviews.GetByIdAsync(image.ReviewId, cancellationToken) ?? throw ServiceReviewRules.NotFound("ảnh");
        if (!review.IsVisible && role != AppRoles.Admin && review.UserId != userId)
        {
            // A hidden review's photos stay with its author, the administrators and the provider that was reviewed.
            var service = await localServices.GetByIdAsync(review.ServiceId, cancellationToken);
            var provider = service is null ? null : await providers.GetByIdAsync(service.ProviderId, cancellationToken);
            if (provider is null || provider.UserId != userId) throw ServiceReviewRules.NotFound("ảnh");
        }
        var content = await fileStorage.OpenReadAsync(image.FileUrl, cancellationToken) ?? throw ServiceReviewRules.NotFound("ảnh");
        return new ReviewImageFile(content, image.ContentType);
    }
}
