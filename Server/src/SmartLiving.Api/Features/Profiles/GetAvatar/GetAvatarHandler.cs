using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class GetAvatarHandler(IUserProfileRepository userProfileRepository, ProfileStoreService store)
{
    /// <exception cref="BusinessException">NOT_FOUND when no avatar file is stored.</exception>
    public async Task<StoredFile> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        if (profile?.AvatarUrl is not { Length: > 0 } path || path.Contains("://", StringComparison.Ordinal))
        {
            throw BusinessException.NotFound("avatar");
        }
        return await store.OpenAsync(path, "avatar", cancellationToken);
    }
}
