using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Profiles;

public sealed class UploadIdentityDocumentHandler(
    IUserRepository userRepository, IIdentityDocumentRepository identityDocumentRepository, IFileStorage fileStorage,
    IUnitOfWork unitOfWork, TimeProvider clock, IMapper mapper, IdentityReviewService review)
{
    /// <summary>
    /// Stores a private identity file. The first ID card is accepted as uploaded; from the second one on, the new card
    /// waits for the managing owner's verification (one pending card at a time) and the owner is notified.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid type or file, IDENTITY_DOCUMENT_LIMIT, IDENTITY_REVIEW_PENDING.
    /// </exception>
    private const int MaxIdentityDocumentsPerUser = 10;

    private static readonly string[] DocTypes =
        [IdentityDocumentType.IdCard, IdentityDocumentType.Passport, IdentityDocumentType.StudentCard, IdentityDocumentType.Other];

    public async Task<IdentityDocumentResponse> HandleAsync(Guid userId, string? docType, FileUpload file, CancellationToken cancellationToken)
    {
        var type = string.IsNullOrWhiteSpace(docType)
            ? throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng chọn loại giấy tờ.", "docType")
            : DocTypes.FirstOrDefault(t => string.Equals(t, docType.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw ProfileValidation.Invalid("docType", "Loại giấy tờ phải là CCCD, hộ chiếu, thẻ sinh viên hoặc khác.");

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        if (user.Role != UserRoles.Resident)
        {
            throw new BusinessException(ErrorKind.Forbidden, "MSG10", "Bạn không có quyền thực hiện thao tác này.");
        }
        if (await identityDocumentRepository.CountAsync(d => d.UserId == userId, cancellationToken) >= MaxIdentityDocumentsPerUser)
        {
            throw new BusinessException(ErrorKind.Conflict, "IDENTITY_DOCUMENT_LIMIT",
                $"Bạn chỉ được tải lên tối đa {MaxIdentityDocumentsPerUser} giấy tờ tuỳ thân.", "file");
        }
        var requiresReview = false;
        if (type == IdentityDocumentType.IdCard)
        {
            var cards = await identityDocumentRepository.FindAsync(d => d.UserId == userId && d.DocType == IdentityDocumentType.IdCard,
                cancellationToken);
            if (cards.Any(d => d.IsPendingReview))
            {
                throw new BusinessException(ErrorKind.Conflict, "IDENTITY_REVIEW_PENDING",
                    "Bạn đang có một CCCD chờ chủ trọ xác minh. Vui lòng chờ kết quả trước khi tải CCCD khác.", "file");
            }
            requiresReview = cards.Count > 0;     // from the second ID card on, the owner verifies it
        }

        var (content, kind) = await ProfileFiles.ReadValidatedAsync(file, ProfileFiles.MaxIdentityDocumentBytes,
            [ProfileFiles.Jpeg, ProfileFiles.Png, ProfileFiles.Pdf], "JPEG, PNG or PDF file up to 5 MB", cancellationToken);
        await using (content)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var path = await fileStorage.StorePrivateAsync(content, $"identity{kind.Extension}", kind.ContentType, cancellationToken);
            var document = new IdentityDocument(Guid.NewGuid(), userId, type, path, now, requiresReview);
            await identityDocumentRepository.AddAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            if (requiresReview)
            {
                foreach (var ownerId in await identityDocumentRepository.ListManagingOwnerIdsAsync(userId, cancellationToken))
                {
                    await review.NotifyAsync(ownerId, "Cư dân cập nhật CCCD mới",
                        $"{user.DisplayName} vừa tải lên căn cước công dân mới. Vui lòng kiểm tra và xác minh.", document.Id, cancellationToken);
                }
            }
            return mapper.Map<IdentityDocumentResponse>(document);
        }
    }
}
