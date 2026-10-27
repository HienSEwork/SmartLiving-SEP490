using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Payments;

/// <summary>Receipt received by the endpoint (multipart) and handed to the handler without ASP.NET types.</summary>
public sealed record EvidenceUpload(Stream Content, string FileName, long Length);

/// <summary>Stored receipt streamed back to the owner or the resident. The caller disposes it.</summary>
public sealed record EvidenceFile(Stream Content, string ContentType, string FileName);

/// <summary>Transfer receipts: JPEG, PNG or PDF up to 5 MB, type detected from the content (BR-08).</summary>
public static class PaymentEvidence
{
    /// <summary>Request-size ceiling of the multipart endpoint; the file limit below is stricter.</summary>
    public const long MaxUploadBytes = 6 * 1024 * 1024;
    public const long MaxFileBytes = 5 * 1024 * 1024;
    private const string Rule = "The receipt must be a JPEG, PNG or PDF file up to 5 MB.";

    private static readonly (string ContentType, string Extension)[] Kinds =
        [("image/jpeg", ".jpg"), ("image/png", ".png"), ("application/pdf", ".pdf")];

    /// <summary>Reads and checks an optional receipt; null when none was sent.</summary>
    public static async Task<(MemoryStream Content, string ContentType, string Extension)?> ReadAsync(EvidenceUpload? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return null;
        }
        if (file.Length > MaxFileBytes)
        {
            throw PaymentRules.Invalid("evidence", Rule);
        }
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await file.Content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxFileBytes)
            {
                await buffer.DisposeAsync();
                throw PaymentRules.Invalid("evidence", Rule);
            }
            buffer.Write(chunk, 0, read);
        }
        var kind = Detect(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (kind is null)
        {
            await buffer.DisposeAsync();
            throw PaymentRules.Invalid("evidence", Rule);
        }
        buffer.Position = 0;
        return (buffer, kind.Value.ContentType, kind.Value.Extension);
    }

    public static string ContentTypeOf(string path) =>
        Kinds.FirstOrDefault(k => path.EndsWith(k.Extension, StringComparison.OrdinalIgnoreCase)).ContentType ?? "application/octet-stream";

    private static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return Kinds[0];
        }
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return Kinds[1];
        }
        if (bytes.Length >= 5 && bytes[..5].SequenceEqual("%PDF-"u8))
        {
            return Kinds[2];
        }
        return null;
    }

    /// <summary>Thrown when no receipt is stored or the file is gone.</summary>
    public static BusinessException NotFound() => BusinessException.NotFound("receipt");
}
