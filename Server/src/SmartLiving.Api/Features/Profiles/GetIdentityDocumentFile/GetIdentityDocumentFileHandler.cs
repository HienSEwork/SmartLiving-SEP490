using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class GetIdentityDocumentFileHandler(IIdentityDocumentRepository identityDocumentRepository, ProfileStoreService store)
{
    /// <exception cref="BusinessException">NOT_FOUND when the document is not the user's or the file is gone.</exception>
    public async Task<StoredFile> HandleAsync(Guid userId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await identityDocumentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null || document.UserId != userId)
        {
            throw BusinessException.NotFound("identity document");     // never reveal other users' documents
        }
        return await store.OpenAsync(document.FileUrl, "identity document", cancellationToken);
    }
}
