using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>The administrator keeps or hides a reported review; the decision, note and time stay on the report.</summary>
public sealed class ResolveReviewReportHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ReviewReport> reports,
    IGenericRepository<ServiceReview> reviews,
    ILocalServiceRepository localServices,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<ReviewReportResponse> HandleAsync(Guid adminId, Guid reportId, ResolveReviewReportRequest request, CancellationToken cancellationToken)
    {
        var report = await reports.GetByIdAsync(reportId, cancellationToken) ?? throw ServiceReviewRules.NotFound("báo cáo");
        if (report.Status != ReviewReportStatus.Open) throw ServiceReviewRules.Conflict("Báo cáo này đã được xử lý.");
        var note = ServiceReviewRules.Required(request.Note, "note", "Ghi chú xử lý", ServiceReviewRules.MaxReasonLength);
        var review = await reviews.GetByIdAsync(report.ReviewId, cancellationToken) ?? throw ServiceReviewRules.NotFound("đánh giá");
        var service = await localServices.GetByIdAsync(review.ServiceId, cancellationToken) ?? throw ServiceReviewRules.NotFound("dịch vụ");
        var now = clock.GetUtcNow().UtcDateTime;
        report.Resolve(request.HideReview, note, adminId, now);
        if (request.HideReview) review.Hide(now);
        await notifications.EnqueueSystemAsync(report.ReportedBy,
            request.HideReview ? "Báo cáo đánh giá được chấp nhận" : "Báo cáo đánh giá bị bác bỏ",
            $"Dịch vụ {service.Name}: {note}", "ReviewReport", report.Id, cancellationToken);
        if (request.HideReview)
            await notifications.EnqueueSystemAsync(review.UserId, "Đánh giá của bạn đã bị ẩn",
                $"Đánh giá về dịch vụ {service.Name} đã bị ẩn: {note}", "LocalService", service.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var imageIds = (await access.ImageIdsAsync([review.Id], cancellationToken))[review.Id].ToList();
        return ServiceReviewRules.ToResponse(report, review, service.Name, imageIds);
    }
}
