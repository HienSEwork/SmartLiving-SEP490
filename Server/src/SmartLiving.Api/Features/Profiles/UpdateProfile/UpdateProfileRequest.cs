namespace SmartLiving.Api.Features.Profiles;

/// <summary>UC-08 Update Profile. Email and role are not editable here.</summary>
public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Phone,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Address);
