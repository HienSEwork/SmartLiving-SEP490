using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>File received by the endpoint (multipart) and handed to the handler without ASP.NET types.</summary>
public sealed record FileUpload(Stream Content, string FileName, long Length);

/// <summary>Private file streamed back to its owner (avatar, identity document). The caller disposes it.</summary>
public sealed record StoredFile(Stream Content, string ContentType, string FileName);

/// <summary>A file type recognised from its content.</summary>
internal sealed record FileKind(string ContentType, string Extension);

/// <summary>BR-08 upload rules of the profile files (avatar, identity documents).</summary>
internal static class ProfileFiles
{
    /// <summary>Request-size ceiling for the multipart endpoints; the per-file limits below are stricter.</summary>
    public const long MaxUploadBytes = 6 * 1024 * 1024;
    public const long MaxAvatarBytes = 2 * 1024 * 1024;
    public const long MaxIdentityDocumentBytes = 5 * 1024 * 1024;

    public static readonly FileKind Jpeg = new("image/jpeg", ".jpg");
    public static readonly FileKind Png = new("image/png", ".png");
    public static readonly FileKind Webp = new("image/webp", ".webp");
    public static readonly FileKind Pdf = new("application/pdf", ".pdf");
    public static readonly FileKind[] All = [Jpeg, Png, Webp, Pdf];

    /// <summary>
    /// BR-08: the type is detected from the file content (the name and the client's content type are not trusted)
    /// and the size is checked on the bytes actually received.
    /// </summary>
    public static async Task<(MemoryStream Content, FileKind Kind)> ReadValidatedAsync(
        FileUpload? file, long maxBytes, FileKind[] allowed, string rule, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The file field is required.", "file");
        }
        if (file.Length > maxBytes)
        {
            throw ProfileValidation.Invalid("file", $"The file must be a {rule}.");
        }

        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await file.Content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                await buffer.DisposeAsync();
                throw ProfileValidation.Invalid("file", $"The file must be a {rule}.");
            }
            buffer.Write(chunk, 0, read);
        }

        var kind = Detect(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (kind is null || !allowed.Contains(kind))
        {
            await buffer.DisposeAsync();
            throw ProfileValidation.Invalid("file", $"The file must be a {rule}.");
        }
        buffer.Position = 0;
        return (buffer, kind);
    }

    private static FileKind? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return Jpeg;
        }
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return Png;
        }
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
        {
            return Webp;
        }
        if (bytes.Length >= 5 && bytes[..5].SequenceEqual("%PDF-"u8))
        {
            return Pdf;
        }
        return null;
    }
}
