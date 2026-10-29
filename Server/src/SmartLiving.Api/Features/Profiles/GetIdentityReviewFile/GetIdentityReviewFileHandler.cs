namespace SmartLiving.Api.Features.Profiles;

public sealed class GetIdentityReviewFileHandler(IdentityReviewService review, ProfileStoreService store)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND outside the owner's residents or when the file is gone.</exception>
    public async Task<StoredFile> HandleAsync(Guid ownerId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await review.GetManagedAsync(ownerId, documentId, cancellationToken);
        return await store.OpenAsync(document.FileUrl, "identity document", cancellationToken);
    }
}
