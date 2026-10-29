using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Profiles;

public sealed class RejectIdentityDocumentHandler(IdentityReviewService review, IUnitOfWork unitOfWork, IMapper mapper)
{
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid reason, NOT_FOUND outside the owner's residents, IDENTITY_NOT_PENDING once decided.
    /// </exception>
    public async Task<IdentityDocumentResponse> HandleAsync(Guid ownerId, Guid documentId, RejectIdentityDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var reason = ProfileValidation.CollapseSpaces(request.Reason);
        if (string.IsNullOrEmpty(reason))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập lý do từ chối.", "reason");
        }
        if (reason.Length is < IdentityReviewService.MinRejectReasonLength or > IdentityReviewService.MaxRejectReasonLength
            || reason.Any(c => c is '<' or '>'))
        {
            throw ProfileValidation.Invalid("reason",
                $"Lý do từ chối phải dài {IdentityReviewService.MinRejectReasonLength}-{IdentityReviewService.MaxRejectReasonLength} ký tự.");
        }

        var document = await review.GetPendingAsync(ownerId, documentId, cancellationToken);
        document.Reject(ownerId, reason, review.Now);
        await review.AuditAsync(ownerId, IdentityReviewAction.Reject, document, reason, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await review.NotifyAsync(document.UserId, "CCCD mới bị từ chối",
            $"Chủ trọ đã từ chối căn cước công dân mới của bạn. Lý do: {reason}. Vui lòng tải lại CCCD hợp lệ.", document.Id, cancellationToken);
        return mapper.Map<IdentityDocumentResponse>(document);
    }
}
