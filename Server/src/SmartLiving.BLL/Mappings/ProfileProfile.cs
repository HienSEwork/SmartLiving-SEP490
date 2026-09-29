using AutoMapper;
using SmartLiving.BLL.DTOs.Profiles;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

/// <summary>Source of <see cref="ProfileResponse"/>: the account plus its optional personal profile.</summary>
public sealed record UserWithProfile(User User, UserProfile? Profile);

/// <summary>AutoMapper profile of FE-02 Profile.</summary>
public sealed class ProfileProfile : Profile
{
    public ProfileProfile()
    {
        CreateMap<UserWithProfile, ProfileResponse>()
            .ForCtorParam(nameof(ProfileResponse.Id), o => o.MapFrom(s => s.User.Id))
            .ForCtorParam(nameof(ProfileResponse.Email), o => o.MapFrom(s => s.User.Email))
            .ForCtorParam(nameof(ProfileResponse.DisplayName), o => o.MapFrom(s => s.User.DisplayName))
            .ForCtorParam(nameof(ProfileResponse.Phone), o => o.MapFrom(s => s.User.Phone))
            .ForCtorParam(nameof(ProfileResponse.Role), o => o.MapFrom(s => s.User.Role))
            .ForCtorParam(nameof(ProfileResponse.AvatarUrl), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.AvatarUrl))
            .ForCtorParam(nameof(ProfileResponse.DateOfBirth), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.DateOfBirth))
            .ForCtorParam(nameof(ProfileResponse.Gender), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.Gender))
            .ForCtorParam(nameof(ProfileResponse.Address), o => o.MapFrom(s => s.Profile == null ? null : s.Profile.Address));
    }
}
