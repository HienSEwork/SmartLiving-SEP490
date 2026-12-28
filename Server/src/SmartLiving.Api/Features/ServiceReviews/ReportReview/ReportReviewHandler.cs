using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>The provider reports a false or abusive review of its service; an administrator decides it.</summary>
public sealed class ReportReviewHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ReviewReport> reports,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<ReviewReportResponse> HandleAsync(Guid providerUserId, Guid reviewId, ReportReviewRequest request, CancellationToken cancellationToken)
    {
        var (review, service) = await access.GetReviewOfOwnServiceAsync(providerUserId, reviewId, cancellationToken);
        if (!review.IsVisible) throw ServiceReviewRules.Conflict("Đánh giá đã bị ẩn.");
        var reason = ServiceReviewRules.Required(request.Reason, "reason", "Lý do báo cáo", ServiceReviewRules.MaxReasonLength);
        if (await reports.AnyAsync(r => r.ReviewId == reviewId && r.Status == ReviewReportStatus.Open, cancellationToken))
            throw ServiceReviewRules.Conflict("Đánh giá này đã có báo cáo đang chờ xử lý.");
        var report = new ReviewReport(Guid.NewGuid(), reviewId, providerUserId, reason, clock.GetUtcNow().UtcDateTime);
        await reports.AddAsync(report, cancellationToken);
        await access.NotifyAdminsAsync("Đánh giá bị báo cáo", $"Dịch vụ {service.Name} báo cáo một đánh giá: {reason}",
            "ReviewReport", report.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var imageIds = (await access.ImageIdsAsync([review.Id], cancellationToken))[review.Id].ToList();
        return ServiceReviewRules.ToResponse(report, review, service.Name, imageIds);
    }
}
