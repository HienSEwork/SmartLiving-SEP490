using Microsoft.AspNetCore.StaticFiles;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>A stored verification file streamed to an authorized reader.</summary>
public sealed record MiniHouseDocumentFile(Stream Content, string ContentType, string FileName);

public sealed class GetMiniHouseDocumentFileHandler(
    MiniHouseAccessService access,
    IMiniHouseDocumentRepository documentRepository,
    IFileStorage fileStorage)
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    /// <exception cref="BusinessException">
    /// 403 for another owner's Mini-House; NOT_FOUND for an unknown document or one given as an external link (the client opens that link itself).
    /// </exception>
    public async Task<MiniHouseDocumentFile> HandleAsync(Guid miniHouseId, Guid documentId, Guid actorId, bool isAdmin,
        CancellationToken cancellationToken)
    {
        await access.GetManagedHouseAsync(miniHouseId, actorId, isAdmin, cancellationToken);
        var document = await documentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null || document.MiniHouseId != miniHouseId || Uri.TryCreate(document.FileUrl, UriKind.Absolute, out var uri) && uri.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            throw BusinessException.NotFound("document file");
        }
        var stream = await fileStorage.OpenReadAsync(document.FileUrl, cancellationToken) ?? throw BusinessException.NotFound("document file");
        var name = Path.GetFileName(document.FileUrl);
        return new MiniHouseDocumentFile(stream, ContentTypes.TryGetContentType(name, out var type) ? type : "application/octet-stream", name);
    }
}
