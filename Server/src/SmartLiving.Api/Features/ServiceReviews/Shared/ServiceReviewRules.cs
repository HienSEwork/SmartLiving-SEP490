using System.Text.RegularExpressions;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Limits, errors and mapping helpers shared by the FE-18 review use cases.</summary>
internal static partial class ServiceReviewRules
{
    /// <summary>A resident may review only once the first contact through the app is at least this old.</summary>
    public static readonly TimeSpan MinTimeAfterContact = TimeSpan.FromHours(1);

    /// <summary>A repeated tap on Call or Chat within this window is not stored again.</summary>
    public static readonly TimeSpan ContactDedupWindow = TimeSpan.FromMinutes(5);

    /// <summary>The average is shown only from this many visible reviews, so one review cannot define a service.</summary>
    public const int MinReviewsForAverage = 3;

    public const int MaxReviewsListed = 50;
    public const int MaxCommentLength = 1000;
    public const int MaxReplyLength = 500;
    public const int MaxReasonLength = 300;
    public const int MaxImages = 3;
    public const long MaxImageBytes = 5 * 1024 * 1024;

    public static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "SERVICE_REVIEW_STATUS", message);
    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "SERVICE_REVIEW_VALIDATION", message, field);
    public static BusinessException NotFound(string what) => new(ErrorKind.NotFound, "NOT_FOUND", $"Không tìm thấy {what}.");

    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>Required text of at most <paramref name="max"/> characters.</summary>
    public static string Required(string? text, string field, string label, int max)
    {
        var clean = Clean(text);
        if (clean is null || clean.Length > max) throw Invalid(field, $"{label} bắt buộc, tối đa {max} ký tự.");
        return clean;
    }

    /// <summary>An optional comment; phone numbers and links are refused so a review cannot advertise or harass.</summary>
    public static string? CleanComment(string? comment)
    {
        var clean = Clean(comment);
        if (clean is null) return null;
        if (clean.Length > MaxCommentLength) throw Invalid("comment", $"Nhận xét tối đa {MaxCommentLength} ký tự.");
        if (ContactDetails().IsMatch(clean)) throw Invalid("comment", "Nhận xét không được chứa số điện thoại hoặc đường dẫn.");
        return clean;
    }

    /// <summary>The reviewer is shown by given name only, to keep residents' identity private.</summary>
    public static string ReviewerName(string? displayName)
    {
        var parts = (displayName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "Cư dân" : parts[^1];
    }

    public static ServiceReviewResponse ToResponse(ServiceReview review, string reviewerName, IReadOnlyList<Guid> imageIds) =>
        new(review.Id, review.ServiceId, reviewerName, review.Rating, review.Comment, review.ReplyText,
            review.RepliedAt, review.Status, review.CreatedAt, review.UpdatedAt, imageIds);

    public static ReviewReportResponse ToResponse(ReviewReport report, ServiceReview review, string serviceName, IReadOnlyList<Guid> imageIds) =>
        new(report.Id, report.ReviewId, review.ServiceId, serviceName, review.Rating, review.Comment, review.ReplyText,
            review.Status, report.Reason, report.Status, report.CreatedAt, report.ResolvedBy, report.ResolvedAt, report.ResolveNote, imageIds);

    [GeneratedRegex(@"(https?://|www\.)|(\d[\s.\-]?){9,}", RegexOptions.IgnoreCase)]
    private static partial Regex ContactDetails();
}
