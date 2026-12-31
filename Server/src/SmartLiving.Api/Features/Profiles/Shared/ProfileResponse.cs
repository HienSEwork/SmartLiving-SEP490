namespace SmartLiving.Api.Features.Profiles;

/// <summary>
/// FE-02 profile of the signed-in user (account fields + personal profile). <see cref="AvatarUrl"/> is either an
/// absolute URL or a path relative to the API base (<c>profile/avatar?v=…</c>) that needs the bearer token.
/// <see cref="Specialty"/> is set only for a technician in at least one owner's team (FE-14).
/// </summary>
public sealed record ProfileResponse(
    Guid Id,
    string Email,
    string DisplayName,
    string? Phone,
    string Role,
    string? AvatarUrl,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Address,
    string? Specialty = null);

/// <summary>UC-10 identity document of the signed-in resident. The private file path is never exposed.</summary>
public sealed record IdentityDocumentResponse(
    Guid Id,
    string DocType,
    string Status,
    DateTime UploadedAt,
    DateTime? ReviewedAt,
    bool RequiresReview,
    string? RejectReason);

/// <summary>A resident's replacement ID card for the owner to verify, with the card it replaces.</summary>
public sealed record IdentityReviewResponse(
    Guid Id,
    string ResidentName,
    string? ResidentPhone,
    string Status,
    DateTime UploadedAt,
    DateTime? ReviewedAt,
    string? RejectReason,
    Guid? PreviousDocumentId,
    DateTime? PreviousUploadedAt);
