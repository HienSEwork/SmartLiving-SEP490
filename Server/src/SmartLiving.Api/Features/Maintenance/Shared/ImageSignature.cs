namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Recognises an uploaded image from its first bytes. The file name and the client's content type are chosen by the user,
/// so renaming a document to <c>photo.jpg</c> must not make it an image (same rule as the profile files, BR-08).
/// </summary>
internal static class ImageSignature
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string Webp = "image/webp";

    private const int HeaderLength = 12;

    /// <summary>
    /// The image type of the stream (<see cref="Jpeg"/>, <see cref="Png"/> or <see cref="Webp"/>) or null when the content is
    /// none of them. The stream is rewound afterwards; uploaded form files are seekable, anything else is treated as not an image.
    /// </summary>
    public static async Task<string?> DetectAsync(Stream stream)
    {
        if (!stream.CanSeek)
        {
            return null;
        }
        var header = new byte[HeaderLength];
        var total = 0;
        int read;
        while (total < header.Length && (read = await stream.ReadAsync(header.AsMemory(total))) > 0)
        {
            total += read;
        }
        stream.Position = 0;
        return Detect(header.AsSpan(0, total));
    }

    public static string? Detect(ReadOnlySpan<byte> bytes)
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
        return null;
    }

    /// <summary>File extension that matches the detected type; stored files get it instead of the name the user chose.</summary>
    public static string Extension(string imageType) => imageType switch
    {
        Png => ".png",
        Webp => ".webp",
        _ => ".jpg",
    };
}
