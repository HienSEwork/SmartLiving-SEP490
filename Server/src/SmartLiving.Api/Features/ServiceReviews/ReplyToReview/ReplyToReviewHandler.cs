using SmartLiving.Api.Features.Notifications;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>The provider answers a visible review of its own service; the reply is public and may be edited.</summary>
public sealed class ReplyToReviewHandler(
    ServiceReviewAccessService access,
    IUserRepository users,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<ServiceReviewResponse> HandleAsync(Guid providerUserId, Guid reviewId, ReplyToReviewRequest request, CancellationToken cancellationToken)
    {
        var (review, service) = await access.GetReviewOfOwnServiceAsync(providerUserId, reviewId, cancellationToken);
        if (!review.IsVisible) throw ServiceReviewRules.Conflict("Đánh giá đã bị ẩn, không thể phản hồi.");
        var text = ServiceReviewRules.Required(request.Text, "text", "Nội dung phản hồi", ServiceReviewRules.MaxReplyLength);
        var firstReply = review.ReplyText is null;
        review.Reply(text, clock.GetUtcNow().UtcDateTime);
        if (firstReply)
            await notifications.EnqueueSystemAsync(review.UserId, "Nhà cung cấp đã phản hồi đánh giá",
                $"Dịch vụ {service.Name} đã phản hồi đánh giá của bạn.", "LocalService", service.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var name = (await users.GetByIdAsync(review.UserId, cancellationToken))?.DisplayName;
        var imageIds = (await access.ImageIdsAsync([review.Id], cancellationToken))[review.Id].ToList();
        return ServiceReviewRules.ToResponse(review, ServiceReviewRules.ReviewerName(name), imageIds);
    }
}
