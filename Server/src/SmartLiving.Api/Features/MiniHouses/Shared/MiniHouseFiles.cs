namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>
/// BR-08 for Mini-House verification documents: PDF or an image (JPEG, PNG, WEBP), at most 10 MB. The type is detected
/// from the first bytes of the file; the file name and the content type sent by the client are not trusted.
/// </summary>
internal static class MiniHouseFiles
{
    public const long MaxDocumentBytes = 10 * 1024 * 1024;

    /// <summary>The detected content type, or null when the file is not a supported document.</summary>
    public static async Task<string?> DetectContentTypeAsync(Stream content, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = 0;
        while (read < header.Length)
        {
            var n = await content.ReadAsync(header.AsMemory(read), cancellationToken);
            if (n == 0)
            {
                break;
            }
            read += n;
        }
        return Detect(header.AsSpan(0, read));
    }

    private static string? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 5 && bytes[..5].SequenceEqual("%PDF-"u8))
        {
            return "application/pdf";
        }
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }
        return null;
    }
}
