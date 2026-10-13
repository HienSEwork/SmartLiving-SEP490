using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>
/// FE-02 profile of the signed-in user (account fields + personal profile). <see cref="AvatarUrl"/> is either an
/// absolute URL or a path relative to the API base (<c>profile/avatar?v=…</c>) that needs the bearer token.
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
    string? Address);

/// <summary>UC-10 identity document of the signed-in resident. The private file path is never exposed.</summary>
public sealed record IdentityDocumentResponse(
    Guid Id,
    string DocType,
    string Status,
    DateTime UploadedAt,
    DateTime? ReviewedAt);

/// <summary>Private file streamed back to its owner (avatar, identity document). The caller disposes it.</summary>
public sealed record StoredFile(Stream Content, string ContentType, string FileName);
