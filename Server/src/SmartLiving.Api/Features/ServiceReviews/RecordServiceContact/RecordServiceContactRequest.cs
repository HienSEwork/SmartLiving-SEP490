namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Channel the resident used: <c>Call</c> or <c>Chat</c>.</summary>
public sealed record RecordServiceContactRequest(string Channel);

public sealed record RecordServiceContactResponse(Guid Id, DateTime CreatedAt);
