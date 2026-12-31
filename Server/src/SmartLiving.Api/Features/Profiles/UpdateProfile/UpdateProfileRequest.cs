namespace SmartLiving.Api.Features.Profiles;

/// <summary>
/// UC-08 Update Profile. Email and role are not editable here. <see cref="Specialty"/> is for a technician in at least one
/// owner's team (FE-14); left empty, it is kept.
/// </summary>
public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Phone,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Address,
    string? Specialty = null);
