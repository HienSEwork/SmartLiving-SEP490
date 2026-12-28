using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.ServiceReviews;

public sealed record WithdrawServiceReviewResponse(bool Withdrawn);

/// <summary>A resident withdraws their review: it leaves the list and the average, but the row, its reports and photos stay.</summary>
public sealed class WithdrawServiceReviewHandler(
    IGenericRepository<ServiceReview> reviews,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task HandleAsync(Guid userId, Guid serviceId, CancellationToken cancellationToken)
    {
        var found = await reviews.FindAsync(r => r.ServiceId == serviceId && r.UserId == userId, cancellationToken);
        // FindAsync is untracked, so load the tracked row through its id.
        var review = found.Count > 0 ? await reviews.GetByIdAsync(found[0].Id, cancellationToken) : null;
        if (review is null || review.Status == ReviewStatus.Withdrawn) throw ServiceReviewRules.NotFound("đánh giá");
        if (review.Status == ReviewStatus.Hidden) throw ServiceReviewRules.Conflict("Đánh giá của bạn đã bị quản trị viên ẩn, không thể rút lại.");
        review.Withdraw(clock.GetUtcNow().UtcDateTime);
        reviews.Update(review);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
