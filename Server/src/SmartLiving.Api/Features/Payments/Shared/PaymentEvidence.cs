using SmartLiving.Api.Common;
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

    private static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> bytes) =>
        FileSignature.Detect(bytes) is { } type && Kinds.Any(k => k.ContentType == type) ? Kinds.First(k => k.ContentType == type) : null;

    /// <summary>Thrown when no receipt is stored or the file is gone.</summary>
    public static BusinessException NotFound() => BusinessException.NotFound("receipt");
}
