using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>
/// BR-08 for Mini-House verification documents: PDF or an image (JPEG, PNG, WEBP), at most 10 MB. The type is detected
/// from the content (<see cref="FileSignature"/>); the file name and the content type sent by the client are not trusted.
/// </summary>
internal static class MiniHouseFiles
{
    public const long MaxDocumentBytes = 10 * 1024 * 1024;

    /// <summary>Request-size ceiling of the multipart endpoint (file plus form fields); the file limit above is stricter.</summary>
    public const long MaxUploadBytes = 11 * 1024 * 1024;

    /// <summary>The detected content type, or null when the file is not a supported document.</summary>
    public static Task<string?> DetectContentTypeAsync(Stream content, CancellationToken cancellationToken) =>
        FileSignature.DetectAsync(content, cancellationToken);
}
