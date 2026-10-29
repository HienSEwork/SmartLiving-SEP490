using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class ListIdentityReviewsHandler(IIdentityDocumentRepository documents)
{
    public async Task<IReadOnlyList<IdentityReviewResponse>> HandleAsync(Guid ownerId, CancellationToken cancellationToken) =>
        (await documents.ListReviewsForOwnerAsync(ownerId, cancellationToken))
        .Select(r => new IdentityReviewResponse(r.Id, r.ResidentName, r.ResidentPhone, r.Status, r.UploadedAt, r.ReviewedAt,
            r.RejectReason, r.PreviousDocumentId, r.PreviousUploadedAt))
        .ToList();
}
