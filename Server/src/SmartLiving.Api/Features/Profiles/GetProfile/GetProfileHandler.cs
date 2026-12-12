using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class GetProfileHandler(
    IUserRepository userRepository, IUserProfileRepository userProfileRepository, ProfileStoreService store, IMapper mapper)
{
    /// <exception cref="BusinessException">NOT_FOUND when the user does not exist.</exception>
    public async Task<ProfileResponse> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile, await store.SpecialtyOfAsync(user, cancellationToken)));
    }
}
