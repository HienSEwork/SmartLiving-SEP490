namespace SmartLiving.Api.Features.Notifications;

/// <summary>UC-91 Publish Building Announcement to the residents of a Mini-House.</summary>
public sealed record PublishAnnouncementRequest(Guid MiniHouseId, string? Title, string? Content);

/// <summary>UC-91 result: the announcement is stored as one notification per current resident.</summary>
public sealed record AnnouncementResponse(Guid MiniHouseId, string Title, int RecipientCount, DateTime PublishedAt);
