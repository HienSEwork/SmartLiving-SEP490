using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;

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

    private const int MaxLinkLength = 500;

    /// <summary>
    /// A document given as a link must be a web address. Uploaded files are saved under a storage key in the same column,
    /// so any other text could name (and then open) a private file of someone else (BR-05, BR-08).
    /// </summary>
    public static string RequireWebLink(string fileUrl)
    {
        var link = fileUrl.Trim();
        if (link.Length > MaxLinkLength || !Uri.TryCreate(link, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) || uri.Host.Length == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "INVALID_DOCUMENT_LINK",
                $"Đường dẫn tài liệu phải bắt đầu bằng https:// hoặc http:// và tối đa {MaxLinkLength} ký tự.", "fileUrl");
        }
        return link;
    }

    /// <summary>The detected content type, or null when the file is not a supported document.</summary>
    public static Task<string?> DetectContentTypeAsync(Stream content, CancellationToken cancellationToken) =>
        FileSignature.DetectAsync(content, cancellationToken);
}
