namespace SmartLiving.BLL.DTOs.Profiles;

/// <summary>FE-02 profile of the signed-in user (account fields + personal profile).</summary>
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
