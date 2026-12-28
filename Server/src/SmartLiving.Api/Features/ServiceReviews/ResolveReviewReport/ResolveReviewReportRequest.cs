namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Hide the review (the report is upheld) or keep it (dismissed); the note is required either way.</summary>
public sealed record ResolveReviewReportRequest(bool HideReview, string Note);
