using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Reported reviews for the administrator, open ones by default, oldest first.</summary>
public sealed class ListReviewReportsHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ReviewReport> reports,
    IGenericRepository<ServiceReview> reviews,
    ILocalServiceRepository localServices)
{
    public async Task<IReadOnlyList<ReviewReportResponse>> HandleAsync(string? status, CancellationToken cancellationToken)
    {
        var wanted = ServiceReviewRules.Clean(status) ?? ReviewReportStatus.Open;
        if (wanted is not (ReviewReportStatus.Open or ReviewReportStatus.Upheld or ReviewReportStatus.Dismissed))
            throw ServiceReviewRules.Invalid("status", "Trạng thái chỉ là Open, Upheld hoặc Dismissed.");
        var found = (await reports.FindAsync(r => r.Status == wanted, cancellationToken)).OrderBy(r => r.CreatedAt).Take(200).ToList();
        var reviewIds = found.Select(r => r.ReviewId).Distinct().ToList();
        var reviewById = (await reviews.FindAsync(r => reviewIds.Contains(r.Id), cancellationToken)).ToDictionary(r => r.Id);
        var serviceIds = reviewById.Values.Select(r => r.ServiceId).Distinct().ToList();
        var serviceName = (await localServices.FindAsync(s => serviceIds.Contains(s.Id), cancellationToken)).ToDictionary(s => s.Id, s => s.Name);
        var imageIds = await access.ImageIdsAsync(reviewIds, cancellationToken);
        return found.Select(r =>
        {
            var review = reviewById[r.ReviewId];
            return ServiceReviewRules.ToResponse(r, review, serviceName.GetValueOrDefault(review.ServiceId, string.Empty), imageIds[review.Id].ToList());
        }).ToList();
    }
}
