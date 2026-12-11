using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>Source of <see cref="ProfileResponse"/>: the account plus its optional personal profile.</summary>
public sealed record UserWithProfile(User User, UserProfile? Profile, string? Specialty = null);

/// <summary>AutoMapper profile of FE-02 Profile.</summary>
public sealed class ProfileProfile : Profile
{
    /// <summary>Route (relative to the API base) that streams an uploaded avatar.</summary>
    public const string AvatarRoute = "profile/avatar";

    public ProfileProfile()
    {
        CreateMap<UserWithProfile, ProfileResponse>()
            .ForCtorParam(nameof(ProfileResponse.Id), o => o.MapFrom(s => s.User.Id))
            .ForCtorParam(nameof(ProfileResponse.Email), o => o.MapFrom(s => s.User.Email))
            .ForCtorParam(nameof(ProfileResponse.DisplayName), o => o.MapFrom(s => s.User.DisplayName))
            .ForCtorParam(nameof(ProfileResponse.Phone), o => o.MapFrom(s => s.User.Phone))
            .ForCtorParam(nameof(ProfileResponse.Role), o => o.MapFrom(s => s.User.Role))
            .ForCtorParam(nameof(ProfileResponse.AvatarUrl), o => o.MapFrom(s => AvatarUrl(s.Profile)))
            .ForCtorParam(nameof(ProfileResponse.DateOfBirth), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.DateOfBirth))
            .ForCtorParam(nameof(ProfileResponse.Gender), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.Gender))
            .ForCtorParam(nameof(ProfileResponse.Address), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.Address))
            .ForCtorParam(nameof(ProfileResponse.Specialty), o => o.MapFrom(s => s.Specialty));

        CreateMap<IdentityDocument, IdentityDocumentResponse>();
    }

    /// <summary>Absolute URLs pass through; stored files are served by <see cref="AvatarRoute"/> (versioned for caching).</summary>
    private static string? AvatarUrl(UserProfile? profile) =>
        profile?.AvatarUrl is not { Length: > 0 } stored ? null
        : stored.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || stored.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? stored
        : $"{AvatarRoute}?v={profile.UpdatedAt.Ticks}";
}
