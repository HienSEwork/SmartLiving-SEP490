using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>All reviews, newest first (the latest 200), optionally by status or service, so an administrator can look beyond reported ones.</summary>
public sealed class ListAllServiceReviewsHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ServiceReview> reviews,
    IGenericRepository<ReviewReport> reports,
    ILocalServiceRepository localServices,
    IUserRepository users)
{
    public async Task<IReadOnlyList<AdminReviewResponse>> HandleAsync(string? status, Guid? serviceId, CancellationToken cancellationToken)
    {
        var wanted = ServiceReviewRules.Clean(status);
        if (wanted is not null && wanted is not (ReviewStatus.Visible or ReviewStatus.Hidden or ReviewStatus.Withdrawn))
            throw ServiceReviewRules.Invalid("status", "Trạng thái chỉ là Visible, Hidden hoặc Withdrawn.");
        var found = (await reviews.FindAsync(r => (wanted == null || r.Status == wanted) && (serviceId == null || r.ServiceId == serviceId), cancellationToken))
            .OrderByDescending(r => r.CreatedAt).Take(200).ToList();
        var ids = found.Select(r => r.Id).ToList();
        var serviceIds = found.Select(r => r.ServiceId).Distinct().ToList();
        var userIds = found.Select(r => r.UserId).Distinct().ToList();
        var serviceName = (await localServices.FindAsync(s => serviceIds.Contains(s.Id), cancellationToken)).ToDictionary(s => s.Id, s => s.Name);
        var names = (await users.FindAsync(u => userIds.Contains(u.Id), cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
        var reportCount = (await reports.FindAsync(r => ids.Contains(r.ReviewId), cancellationToken)).GroupBy(r => r.ReviewId).ToDictionary(g => g.Key, g => g.Count());
        var imageIds = await access.ImageIdsAsync(ids, cancellationToken);
        return found.Select(r => new AdminReviewResponse(r.Id, r.ServiceId, serviceName.GetValueOrDefault(r.ServiceId, string.Empty),
            ServiceReviewRules.ReviewerName(names.GetValueOrDefault(r.UserId)), r.Rating, r.Comment, r.ReplyText, r.Status, r.CreatedAt,
            reportCount.GetValueOrDefault(r.Id), imageIds[r.Id].ToList())).ToList();
    }
}
