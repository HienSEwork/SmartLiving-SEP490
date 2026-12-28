using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Hidden reviews of one of the caller's services, newest first, each with the administrator's note from the upheld report.</summary>
public sealed class ListHiddenReviewsHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ServiceReview> reviews,
    IGenericRepository<ReviewReport> reports,
    IUserRepository users)
{
    public async Task<IReadOnlyList<HiddenReviewResponse>> HandleAsync(Guid providerUserId, Guid serviceId, CancellationToken cancellationToken)
    {
        await access.GetOwnServiceAsync(providerUserId, serviceId, cancellationToken);
        var hidden = (await reviews.FindAsync(r => r.ServiceId == serviceId && r.Status == ReviewStatus.Hidden, cancellationToken))
            .OrderByDescending(r => r.UpdatedAt).Take(100).ToList();
        var ids = hidden.Select(r => r.Id).ToList();
        var upheld = (await reports.FindAsync(r => ids.Contains(r.ReviewId) && r.Status == ReviewReportStatus.Upheld, cancellationToken))
            .OrderByDescending(r => r.ResolvedAt).ToLookup(r => r.ReviewId);
        var userIds = hidden.Select(r => r.UserId).Distinct().ToList();
        var names = (await users.FindAsync(u => userIds.Contains(u.Id), cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
        var imageIds = await access.ImageIdsAsync(ids, cancellationToken);
        return hidden.Select(r =>
        {
            var report = upheld[r.Id].FirstOrDefault();
            return new HiddenReviewResponse(
                ServiceReviewRules.ToResponse(r, ServiceReviewRules.ReviewerName(names.GetValueOrDefault(r.UserId)), imageIds[r.Id].ToList()),
                report?.ResolveNote, report?.ResolvedAt);
        }).ToList();
    }
}
