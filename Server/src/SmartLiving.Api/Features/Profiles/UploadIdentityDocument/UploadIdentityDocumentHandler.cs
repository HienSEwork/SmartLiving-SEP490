using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Profiles;

public sealed class UploadIdentityDocumentHandler(
    IUserRepository userRepository, IIdentityDocumentRepository identityDocumentRepository, IFileStorage fileStorage,
    IUnitOfWork unitOfWork, TimeProvider clock, IMapper mapper)
{
    private const int MaxIdentityDocumentsPerUser = 10;

    private static readonly string[] DocTypes =
        [IdentityDocumentType.IdCard, IdentityDocumentType.Passport, IdentityDocumentType.StudentCard, IdentityDocumentType.Other];

    public async Task<IdentityDocumentResponse> HandleAsync(Guid userId, string? docType, FileUpload file, CancellationToken cancellationToken)
    {
        var type = string.IsNullOrWhiteSpace(docType)
            ? throw new BusinessException(ErrorKind.Validation, "MSG02", "The document type field is required.", "docType")
            : DocTypes.FirstOrDefault(t => string.Equals(t, docType.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw ProfileValidation.Invalid("docType", "Document type must be IdCard, Passport, StudentCard or Other.");

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        if (user.Role != UserRoles.Resident)
        {
            throw new BusinessException(ErrorKind.Forbidden, "MSG10", "You do not have permission to perform this action.");
        }
        if (await identityDocumentRepository.CountAsync(d => d.UserId == userId, cancellationToken) >= MaxIdentityDocumentsPerUser)
        {
            throw new BusinessException(ErrorKind.Conflict, "IDENTITY_DOCUMENT_LIMIT",
                $"You can upload at most {MaxIdentityDocumentsPerUser} identity documents.", "file");
        }

        var (content, kind) = await ProfileFiles.ReadValidatedAsync(file, ProfileFiles.MaxIdentityDocumentBytes,
            [ProfileFiles.Jpeg, ProfileFiles.Png, ProfileFiles.Pdf], "JPEG, PNG or PDF file up to 5 MB", cancellationToken);
        await using (content)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var path = await fileStorage.StorePrivateAsync(content, $"identity{kind.Extension}", kind.ContentType, cancellationToken);
            var document = new IdentityDocument(Guid.NewGuid(), userId, type, path, now);
            await identityDocumentRepository.AddAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return mapper.Map<IdentityDocumentResponse>(document);
        }
    }
}
