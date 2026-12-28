using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>An uploaded photo; <see cref="DetectedType"/> comes from the file content, never from the name or content type the client sent.</summary>
public sealed record ReviewImageUpload(string FileName, long Length, Stream Content, string? DetectedType);

/// <summary>Recognises JPEG, PNG and WebP from the first bytes (same rule as the maintenance and profile photos).</summary>
internal static class ReviewImageSignature
{
    public static async Task<string?> DetectAsync(Stream stream)
    {
        if (!stream.CanSeek) return null;
        var header = new byte[12]; var total = 0; int read;
        while (total < header.Length && (read = await stream.ReadAsync(header.AsMemory(total))) > 0) total += read;
        stream.Position = 0;
        return Detect(header.AsSpan(0, total));
    }

    private static string? Detect(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "image/png";
        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }

    public static string Extension(string type) => type switch { "image/png" => ".png", "image/webp" => ".webp", _ => ".jpg" };

    public static async Task<T> WithUploadsAsync<T>(IEnumerable<IFormFile>? files, Func<IReadOnlyList<ReviewImageUpload>, Task<T>> action)
    {
        var streams = new List<Stream>();
        try
        {
            var uploads = new List<ReviewImageUpload>();
            foreach (var file in files ?? [])
            {
                var stream = file.OpenReadStream(); streams.Add(stream);
                uploads.Add(new ReviewImageUpload(file.FileName, file.Length, stream, await DetectAsync(stream)));
            }
            return await action(uploads);
        }
        finally { foreach (var stream in streams) await stream.DisposeAsync(); }
    }

    public static void Validate(IReadOnlyList<ReviewImageUpload> images)
    {
        if (images.Count > ServiceReviewRules.MaxImages)
            throw ServiceReviewRules.Invalid("images", $"Chỉ đính kèm tối đa {ServiceReviewRules.MaxImages} ảnh.");
        foreach (var image in images)
        {
            if (image.Length is <= 0 or > ServiceReviewRules.MaxImageBytes)
                throw ServiceReviewRules.Invalid("images", $"Mỗi ảnh tối đa {ServiceReviewRules.MaxImageBytes / 1024 / 1024} MB.");
            if (image.DetectedType is null)
                throw ServiceReviewRules.Invalid("images", "Chỉ nhận ảnh JPEG, PNG hoặc WebP. Hệ thống kiểm tra nội dung tệp, đổi đuôi tệp không có tác dụng.");
        }
    }
}
