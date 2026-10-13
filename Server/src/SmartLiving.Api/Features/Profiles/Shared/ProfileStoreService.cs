using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>Personal profile row and private files shared by the FE-02 use cases.</summary>
public sealed class ProfileStoreService(IUserProfileRepository userProfileRepository, IFileStorage fileStorage)
{
    /// <summary>The user's profile, added (not yet saved) when it does not exist.</summary>
    public async Task<UserProfile> GetOrCreateProfileAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = new UserProfile(userId, now);
            await userProfileRepository.AddAsync(profile, cancellationToken);
        }
        return profile;
    }

    /// <summary>Opens a stored private file; NOT_FOUND (<paramref name="what"/>) when it is gone.</summary>
    public async Task<StoredFile> OpenAsync(string path, string what, CancellationToken cancellationToken)
    {
        var stream = await fileStorage.OpenReadAsync(path, cancellationToken) ?? throw BusinessException.NotFound(what);
        var kind = ProfileFiles.All.FirstOrDefault(k => path.EndsWith(k.Extension, StringComparison.OrdinalIgnoreCase));
        return new StoredFile(stream, kind?.ContentType ?? "application/octet-stream", Path.GetFileName(path));
    }
}
