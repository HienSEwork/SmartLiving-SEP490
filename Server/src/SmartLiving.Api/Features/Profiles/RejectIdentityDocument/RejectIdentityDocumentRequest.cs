namespace SmartLiving.Api.Features.Profiles;

/// <summary>Why the new ID card is refused, shown to the resident.</summary>
public sealed record RejectIdentityDocumentRequest(string? Reason);
