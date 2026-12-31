namespace SmartLiving.Api.Common;

/// <summary>
/// BR-08: what an uploaded file really is, read from its bytes. The file name and the content type come from the user,
/// so a document renamed to <c>photo.jpg</c>, or a text file that only starts with "%PDF-", is not accepted. Besides the
/// leading signature the structure is checked: a PNG must open with its IHDR chunk and close with IEND, a PDF must end
/// with "%%EOF", a WebP must hold a VP8 chunk and a JPEG must continue with a real marker.
/// </summary>
public static class FileSignature
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string Webp = "image/webp";
    public const string Pdf = "application/pdf";

    public static readonly string[] Images = [Jpeg, Png, Webp];

    private const int HeadLength = 16;
    private const int TailLength = 1024;
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>The type of the whole file in <paramref name="bytes"/>, or null when it is none of the supported types.</summary>
    public static string? Detect(ReadOnlySpan<byte> bytes)
    {
        var head = bytes[..Math.Min(bytes.Length, HeadLength)];
        var tail = bytes[Math.Max(0, bytes.Length - TailLength)..];
        return Detect(head, tail);
    }

    /// <summary>
    /// The type of a seekable stream (an uploaded form file), read from its first and last bytes. The stream is rewound;
    /// a stream that cannot seek is treated as unknown.
    /// </summary>
    public static async Task<string?> DetectAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (!stream.CanSeek)
        {
            return null;
        }
        var length = stream.Length;
        stream.Position = 0;
        var head = await ReadAsync(stream, (int)Math.Min(length, HeadLength), cancellationToken);
        stream.Position = Math.Max(0, length - TailLength);
        var tail = await ReadAsync(stream, (int)Math.Min(length, TailLength), cancellationToken);
        stream.Position = 0;
        return Detect(head, tail);
    }

    /// <summary>File extension of a detected type; stored files get it instead of the name the user chose.</summary>
    public static string Extension(string type) => type switch
    {
        Png => ".png",
        Webp => ".webp",
        Pdf => ".pdf",
        _ => ".jpg",
    };

    private static string? Detect(ReadOnlySpan<byte> head, ReadOnlySpan<byte> tail)
    {
        // JPEG: start-of-image, then the first segment marker (APPn, quantisation table, frame, comment...).
        if (head.Length >= 4 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF && head[3] is >= 0xC0 and <= 0xFE and not 0xD8 and not 0xD9)
        {
            return Jpeg;
        }
        if (head.Length >= 16 && head[..8].SequenceEqual(PngMagic) && head[12..16].SequenceEqual("IHDR"u8) && tail.IndexOf("IEND"u8) >= 0)
        {
            return Png;
        }
        if (head.Length >= 16 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8) && head[12..15].SequenceEqual("VP8"u8)
            && head[15] is (byte)' ' or (byte)'L' or (byte)'X')
        {
            return Webp;
        }
        if (head.Length >= 5 && head[..5].SequenceEqual("%PDF-"u8) && tail.IndexOf("%%EOF"u8) >= 0)
        {
            return Pdf;
        }
        return null;
    }

    private static async Task<byte[]> ReadAsync(Stream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        var total = 0;
        int read;
        while (total < count && (read = await stream.ReadAsync(buffer.AsMemory(total), cancellationToken)) > 0)
        {
            total += read;
        }
        return total == count ? buffer : buffer[..total];
    }
}
