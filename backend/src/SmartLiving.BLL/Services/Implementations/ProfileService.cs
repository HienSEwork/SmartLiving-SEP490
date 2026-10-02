using AutoMapper;
using SmartLiving.BLL.DTOs.Profiles;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Mappings;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class ProfileService(
    IUserRepository userRepository,
    IUserProfileRepository userProfileRepository,
    IMapper mapper) : IProfileService
{
    public async Task<ProfileResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile));
    }
}
