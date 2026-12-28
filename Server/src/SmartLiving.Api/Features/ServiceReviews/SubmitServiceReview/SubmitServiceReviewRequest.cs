namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Stars from 1 to 5 and an optional comment without phone numbers or links.</summary>
public sealed record SubmitServiceReviewRequest(int Rating, string? Comment);
