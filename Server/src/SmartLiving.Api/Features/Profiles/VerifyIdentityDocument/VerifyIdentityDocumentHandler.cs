using AutoMapper;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Profiles;

public sealed class VerifyIdentityDocumentHandler(IdentityReviewService review, IUnitOfWork unitOfWork, IMapper mapper)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND outside the owner's residents, IDENTITY_NOT_PENDING once decided.</exception>
    public async Task<IdentityDocumentResponse> HandleAsync(Guid ownerId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await review.GetPendingAsync(ownerId, documentId, cancellationToken);
        document.Verify(ownerId, review.Now);
        await review.AuditAsync(ownerId, IdentityReviewAction.Verify, document, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await review.NotifyAsync(document.UserId, "CCCD mới đã được xác minh",
            "Chủ trọ đã xác minh căn cước công dân mới của bạn.", document.Id, cancellationToken);
        return mapper.Map<IdentityDocumentResponse>(document);
    }
}
