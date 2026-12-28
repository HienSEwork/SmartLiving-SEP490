namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>One review as residents, the provider and administrators see it; the reviewer is shown by given name only.</summary>
public sealed record ServiceReviewResponse(Guid Id, Guid ServiceId, string ReviewerName, int Rating, string? Comment,
    string? ReplyText, DateTime? RepliedAt, string Status, DateTime CreatedAt, DateTime UpdatedAt,
    IReadOnlyList<Guid> ImageIds);

/// <summary>Number of visible reviews; the average stays empty until there are enough of them.</summary>
public sealed record ServiceReviewSummary(int Count, double? Average);

public sealed record ServiceReviewListResponse(ServiceReviewSummary Summary, IReadOnlyList<ServiceReviewResponse> Items);

/// <summary>A hidden review with the administrator's note, for the provider whose service it is about.</summary>
public sealed record HiddenReviewResponse(ServiceReviewResponse Review, string? Reason, DateTime? HiddenAt);

/// <summary>One review in the administrator's full list, with its service and how often it was reported.</summary>
public sealed record AdminReviewResponse(Guid Id, Guid ServiceId, string ServiceName, string ReviewerName, int Rating,
    string? Comment, string? ReplyText, string Status, DateTime CreatedAt, int ReportCount, IReadOnlyList<Guid> ImageIds);

/// <summary>A reported review with the complaint and its decision, for the administrator queue.</summary>
public sealed record ReviewReportResponse(Guid Id, Guid ReviewId, Guid ServiceId, string ServiceName, int Rating,
    string? Comment, string? ReplyText, string ReviewStatus, string Reason, string Status, DateTime CreatedAt,
    Guid? ResolvedBy, DateTime? ResolvedAt, string? ResolveNote, IReadOnlyList<Guid> ImageIds);
