using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Profiles;

public sealed class UpdateAvatarHandler(
    IUserRepository userRepository, ProfileStoreService store, IFileStorage fileStorage, IUnitOfWork unitOfWork,
    TimeProvider clock, IMapper mapper)
{
    public async Task<ProfileResponse> HandleAsync(Guid userId, FileUpload file, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var (content, kind) = await ProfileFiles.ReadValidatedAsync(file, ProfileFiles.MaxAvatarBytes,
            [ProfileFiles.Jpeg, ProfileFiles.Png, ProfileFiles.Webp], "JPEG, PNG or WebP image up to 2 MB", cancellationToken);
        await using (content)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var path = await fileStorage.StorePrivateAsync(content, $"avatar{kind.Extension}", kind.ContentType, cancellationToken);
            var profile = await store.GetOrCreateProfileAsync(userId, now, cancellationToken);
            profile.Update(path, profile.DateOfBirth, profile.Gender, profile.Address, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile, await store.SpecialtyOfAsync(user, cancellationToken)));
        }
    }
}
