namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Public reply of the provider, at most 500 characters.</summary>
public sealed record ReplyToReviewRequest(string Text);
