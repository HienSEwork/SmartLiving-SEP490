using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Sets the photos of the resident's own review; the new photos replace the old ones, and sending none removes them.</summary>
public sealed class UploadReviewImagesHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ServiceReview> reviews,
    IGenericRepository<ServiceReviewImage> images,
    IUserRepository users,
    IFileStorage fileStorage,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<ServiceReviewResponse> HandleAsync(Guid userId, Guid serviceId, IReadOnlyList<ReviewImageUpload> uploads, CancellationToken cancellationToken)
    {
        ReviewImageSignature.Validate(uploads);
        await access.GetPublishedServiceAsync(serviceId, cancellationToken);
        var found = await reviews.FindAsync(r => r.ServiceId == serviceId && r.UserId == userId, cancellationToken);
        var review = found.Count > 0 ? await reviews.GetByIdAsync(found[0].Id, cancellationToken) : null;
        if (review is null) throw ServiceReviewRules.Conflict("Hãy gửi đánh giá trước khi đính kèm ảnh.");
        if (!review.IsVisible) throw ServiceReviewRules.Conflict("Đánh giá của bạn đã bị ẩn, không thể chỉnh sửa.");

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var old in await images.FindAsync(i => i.ReviewId == review.Id, cancellationToken))
            if (await images.GetByIdAsync(old.Id, cancellationToken) is { } tracked) images.Remove(tracked);
        foreach (var upload in uploads)
        {
            var type = upload.DetectedType!;
            var path = await fileStorage.StorePrivateAsync(upload.Content, "image" + ReviewImageSignature.Extension(type), type, cancellationToken);
            await images.AddAsync(new ServiceReviewImage(Guid.NewGuid(), review.Id, path, type, now), cancellationToken);
        }
        review.Edit(review.Rating, review.Comment, now);
        reviews.Update(review);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var ids = (await access.ImageIdsAsync([review.Id], cancellationToken))[review.Id].ToList();
        var name = (await users.GetByIdAsync(userId, cancellationToken))?.DisplayName;
        return ServiceReviewRules.ToResponse(review, ServiceReviewRules.ReviewerName(name), ids);
    }
}
