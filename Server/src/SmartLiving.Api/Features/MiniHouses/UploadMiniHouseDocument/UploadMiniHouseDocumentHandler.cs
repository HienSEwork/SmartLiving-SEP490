using AutoMapper;
using SmartLiving.Api.Common;
using Microsoft.AspNetCore.Http;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class UploadMiniHouseDocumentHandler(
    MiniHouseAccessService access,
    IMiniHouseDocumentRepository documentRepository,
    IFileStorage fileStorage,
    IMapper mapper,
    TimeProvider clock)
{
    private static readonly HashSet<string> ValidKinds = new(StringComparer.OrdinalIgnoreCase)
    {
        MiniHouseDocumentKind.Ownership,
        MiniHouseDocumentKind.BusinessLicense,
        MiniHouseDocumentKind.FireSafety,
        MiniHouseDocumentKind.Other
    };

    public async Task<MiniHouseDocumentResponse> HandleAsync(
        Guid miniHouseId,
        string? kind,
        string? fileUrl,
        IFormFile? file,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(miniHouseId, actorId, isAdmin, cancellationToken);
        MiniHouseAccessService.EnsureDocumentsEditable(house);

        if (string.IsNullOrWhiteSpace(kind) || !ValidKinds.TryGetValue(kind.Trim(), out var normalizedKind))
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "INVALID_DOCUMENT_KIND",
                "Loại tài liệu phải là: Ownership, BusinessLicense, FireSafety hoặc Other.",
                "kind");
        }

        string resolvedUrl;
        if (file is { Length: > 0 })
        {
            if (file.Length > MiniHouseFiles.MaxDocumentBytes)
            {
                throw new BusinessException(
                    ErrorKind.Validation,
                    "FILE_TOO_LARGE",
                    "Dung lượng tệp tối đa cho phép là 10 MB.",
                    "file");
            }

            string? contentType;
            await using (var header = file.OpenReadStream())
            {
                contentType = await MiniHouseFiles.DetectContentTypeAsync(header, cancellationToken);
            }
            if (contentType is null)
            {
                throw new BusinessException(
                    ErrorKind.Validation,
                    "INVALID_FILE_TYPE",
                    "Tài liệu phải là tệp PDF hoặc ảnh (JPG, PNG, WEBP).",
                    "file");
            }

            await using var stream = file.OpenReadStream();
            // Saved under the detected type: the extension decides the content type it is served with later.
            resolvedUrl = await fileStorage.StorePrivateAsync(stream, "document" + FileSignature.Extension(contentType), contentType, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(fileUrl))
        {
            resolvedUrl = MiniHouseFiles.RequireWebLink(fileUrl);
        }
        else
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "FILE_REQUIRED",
                "Vui lòng chọn tệp tài liệu hoặc nhập đường dẫn tài liệu.",
                "file");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var document = new MiniHouseDocument(
            Guid.NewGuid(),
            miniHouseId,
            normalizedKind,
            resolvedUrl,
            actorId,
            now);

        await documentRepository.AddAsync(document, cancellationToken);
        await access.SaveAsync(cancellationToken);

        return mapper.Map<MiniHouseDocumentResponse>(document);
    }
}
