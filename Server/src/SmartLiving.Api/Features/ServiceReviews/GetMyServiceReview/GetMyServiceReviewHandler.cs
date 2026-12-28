using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>The caller's own review of a service (visible or hidden), or nothing when there is none or it was withdrawn.</summary>
public sealed class GetMyServiceReviewHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ServiceReview> reviews,
    IUserRepository users)
{
    public async Task<ServiceReviewResponse?> HandleAsync(Guid userId, Guid serviceId, CancellationToken cancellationToken)
    {
        var found = await reviews.FindAsync(r => r.ServiceId == serviceId && r.UserId == userId && r.Status != ReviewStatus.Withdrawn, cancellationToken);
        if (found.Count == 0) return null;
        var review = found[0];
        var name = (await users.GetByIdAsync(userId, cancellationToken))?.DisplayName;
        var imageIds = (await access.ImageIdsAsync([review.Id], cancellationToken))[review.Id].ToList();
        return ServiceReviewRules.ToResponse(review, ServiceReviewRules.ReviewerName(name), imageIds);
    }
}
