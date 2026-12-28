using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>A resident rates and comments on a service; one review per resident and service, edited in place.</summary>
public sealed class SubmitServiceReviewHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ServiceContact> contacts,
    IGenericRepository<ServiceReview> reviews,
    IServiceProviderRepository providers,
    IUserRepository users,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IConfiguration configuration,
    TimeProvider clock)
{
    public async Task<ServiceReviewResponse> HandleAsync(Guid userId, Guid serviceId, SubmitServiceReviewRequest request, CancellationToken cancellationToken)
    {
        var service = await access.GetPublishedServiceAsync(serviceId, cancellationToken);
        if (request.Rating is < 1 or > 5) throw ServiceReviewRules.Invalid("rating", "Điểm đánh giá từ 1 đến 5 sao.");
        var comment = ServiceReviewRules.CleanComment(request.Comment);
        var now = clock.GetUtcNow().UtcDateTime;
        // Proof of contact: the first Call or Chat made on SmartLiving must be old enough, so a review is not posted in the same tap.
        // ServiceReviews:MinMinutesAfterContact (default 60) lets a test environment shorten the wait.
        var wait = TimeSpan.FromMinutes(Math.Max(0, configuration.GetValue("ServiceReviews:MinMinutesAfterContact", (int)ServiceReviewRules.MinTimeAfterContact.TotalMinutes)));
        var contactedBefore = now - wait;
        if (!await contacts.AnyAsync(c => c.ServiceId == serviceId && c.UserId == userId && c.CreatedAt <= contactedBefore, cancellationToken))
            throw ServiceReviewRules.Conflict($"Bạn cần liên hệ dịch vụ trên SmartLiving (bấm Gọi hoặc Sao chép số điện thoại) và đợi ít nhất {(int)wait.TotalMinutes} phút trước khi đánh giá.");

        // FindAsync is untracked, so load the tracked row by its unique pair through the id.
        var existing = (await reviews.FindAsync(r => r.ServiceId == serviceId && r.UserId == userId, cancellationToken));
        var review = existing.Count > 0 ? await reviews.GetByIdAsync(existing[0].Id, cancellationToken) : null;
        var isNew = review is null;
        var restored = false;
        if (review is null)
        {
            review = new ServiceReview(Guid.NewGuid(), serviceId, userId, request.Rating, comment, now);
            await reviews.AddAsync(review, cancellationToken);
        }
        else
        {
            if (review.Status == ReviewStatus.Hidden) throw ServiceReviewRules.Conflict("Đánh giá của bạn đã bị ẩn, không thể chỉnh sửa.");
            restored = review.Status == ReviewStatus.Withdrawn;
            review.Edit(request.Rating, comment, now);
            reviews.Update(review);
        }

        if ((isNew || restored) && await providers.GetByIdAsync(service.ProviderId, cancellationToken) is { } provider)
            await notifications.EnqueueSystemAsync(provider.UserId, "Có đánh giá mới",
                $"Dịch vụ {service.Name} nhận được đánh giá {request.Rating} sao.", "LocalService", service.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var name = (await users.GetByIdAsync(userId, cancellationToken))?.DisplayName;
        var imageIds = (await access.ImageIdsAsync([review.Id], cancellationToken))[review.Id].ToList();
        return ServiceReviewRules.ToResponse(review, ServiceReviewRules.ReviewerName(name), imageIds);
    }
}
