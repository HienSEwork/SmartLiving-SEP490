namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Why the provider says the review is false or abusive, at most 300 characters.</summary>
public sealed record ReportReviewRequest(string Reason);
