using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Photo limits of FE-17: enough pictures for an administrator to confirm the place exists and for a resident to find it.</summary>
internal static class ProviderPhotoRules
{
    public const int MinStorefront = 1;
    public const int MaxStorefront = 2;
    public const int MinCloseup = 2;
    public const int MaxCloseup = 4;
    public const long MaxBytes = 5 * 1024 * 1024;

    public const string Missing = "Cần ít nhất 1 ảnh mặt tiền và 2 ảnh cận cảnh (biển hiệu, quầy hàng hoặc sản phẩm) trước khi gửi duyệt.";

    public static int Max(string kind) => kind == ProviderPhotoKind.Storefront ? MaxStorefront : MaxCloseup;
    public static bool IsKind(string? kind) => kind is ProviderPhotoKind.Storefront or ProviderPhotoKind.Closeup;

    public static bool Complete(IEnumerable<ProviderPhoto> photos)
    {
        var storefront = 0; var closeup = 0;
        foreach (var photo in photos)
        {
            if (photo.Kind == ProviderPhotoKind.Storefront) storefront++;
            else if (photo.Kind == ProviderPhotoKind.Closeup) closeup++;
        }
        return storefront >= MinStorefront && closeup >= MinCloseup;
    }
}

/// <summary>An uploaded photo; <see cref="DetectedType"/> comes from the file content, never from the name or content type the client sent.</summary>
public sealed record ProviderPhotoUpload(string FileName, long Length, Stream Content, string? DetectedType);

internal static class ProviderImageSignature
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

    public static async Task<T> WithUploadsAsync<T>(IEnumerable<IFormFile>? files, Func<IReadOnlyList<ProviderPhotoUpload>, Task<T>> action)
    {
        var streams = new List<Stream>();
        try
        {
            var uploads = new List<ProviderPhotoUpload>();
            foreach (var file in files ?? [])
            {
                var stream = file.OpenReadStream(); streams.Add(stream);
                uploads.Add(new ProviderPhotoUpload(file.FileName, file.Length, stream, await DetectAsync(stream)));
            }
            return await action(uploads);
        }
        finally { foreach (var stream in streams) await stream.DisposeAsync(); }
    }
}
