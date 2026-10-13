namespace SmartLiving.Domain.Entities;

public static class MiniHouseDocumentKind
{
    public const string Ownership = "Ownership";
    public const string BusinessLicense = "BusinessLicense";
    public const string FireSafety = "FireSafety";
    public const string Other = "Other";
}

/// <summary>Verification file submitted for a Mini-House (FE-03, FE-20).</summary>
public sealed class MiniHouseDocument
{
    public Guid Id { get; private set; }
    public Guid MiniHouseId { get; private set; }
    public string Kind { get; private set; } = MiniHouseDocumentKind.Ownership;
    public string FileUrl { get; private set; } = string.Empty;
    public Guid UploadedBy { get; private set; }
    public DateTime UploadedAt { get; private set; }

    private MiniHouseDocument() { }

    public MiniHouseDocument(Guid id, Guid miniHouseId, string kind, string fileUrl, Guid uploadedBy, DateTime now)
    {
        Id = id; MiniHouseId = miniHouseId; Kind = kind; FileUrl = fileUrl; UploadedBy = uploadedBy; UploadedAt = now;
    }
}
