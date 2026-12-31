using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Recognises an uploaded image from its first bytes. The file name and the client's content type are chosen by the user,
/// so renaming a document to <c>photo.jpg</c> must not make it an image (same rule as the profile files, BR-08).
/// </summary>
internal static class ImageSignature
{
    public const string Jpeg = FileSignature.Jpeg;
    public const string Png = FileSignature.Png;
    public const string Webp = FileSignature.Webp;

    /// <summary>
    /// The image type of the stream (<see cref="Jpeg"/>, <see cref="Png"/> or <see cref="Webp"/>) or null when the content is
    /// none of them. The stream is rewound afterwards; uploaded form files are seekable, anything else is treated as not an image.
    /// </summary>
    public static async Task<string?> DetectAsync(Stream stream) =>
        await FileSignature.DetectAsync(stream) is { } type && FileSignature.Images.Contains(type) ? type : null;

    public static string? Detect(ReadOnlySpan<byte> bytes) =>
        FileSignature.Detect(bytes) is { } type && FileSignature.Images.Contains(type) ? type : null;

    /// <summary>File extension that matches the detected type; stored files get it instead of the name the user chose.</summary>
    public static string Extension(string imageType) => imageType switch
    {
        Png => ".png",
        Webp => ".webp",
        _ => ".jpg",
    };
}
