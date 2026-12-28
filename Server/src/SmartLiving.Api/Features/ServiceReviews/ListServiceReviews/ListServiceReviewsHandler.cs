using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Visible reviews of a service, newest first, with the count and (from enough reviews) the average.</summary>
public sealed class ListServiceReviewsHandler(
    ServiceReviewAccessService access,
    ILocalServiceRepository localServices,
    IGenericRepository<ServiceReview> reviews,
    IUserRepository users)
{
    public async Task<ServiceReviewListResponse> HandleAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        if (!await localServices.AnyAsync(s => s.Id == serviceId, cancellationToken)) throw ServiceReviewRules.NotFound("dịch vụ");
        var visible = (await reviews.FindAsync(r => r.ServiceId == serviceId && r.Status == ReviewStatus.Visible, cancellationToken))
            .OrderByDescending(r => r.CreatedAt).ToList();
        double? average = visible.Count >= ServiceReviewRules.MinReviewsForAverage ? Math.Round(visible.Average(r => r.Rating), 1) : null;
        var page = visible.Take(ServiceReviewRules.MaxReviewsListed).ToList();
        var ids = page.Select(r => r.UserId).Distinct().ToList();
        var names = (await users.FindAsync(u => ids.Contains(u.Id), cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
        var imageIds = await access.ImageIdsAsync(page.Select(r => r.Id).ToList(), cancellationToken);
        var items = page.Select(r => ServiceReviewRules.ToResponse(r, ServiceReviewRules.ReviewerName(names.GetValueOrDefault(r.UserId)), imageIds[r.Id].ToList())).ToList();
        return new ServiceReviewListResponse(new ServiceReviewSummary(visible.Count, average), items);
    }
}
