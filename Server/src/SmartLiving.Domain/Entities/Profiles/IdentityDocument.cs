namespace SmartLiving.Domain.Entities;

public static class IdentityDocumentType
{
    public const string IdCard = "IdCard";
    public const string Passport = "Passport";
    public const string StudentCard = "StudentCard";
    public const string Other = "Other";
}

public static class IdentityDocumentStatus
{
    public const string Uploaded = "Uploaded";
    public const string Reviewed = "Reviewed";
    public const string Rejected = "Rejected";
}

/// <summary>Private identity file used for contract verification (FE-02, FE-22).</summary>
public sealed class IdentityDocument
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string DocType { get; private set; } = IdentityDocumentType.IdCard;
    public string FileUrl { get; private set; } = string.Empty;
    public string Status { get; private set; } = IdentityDocumentStatus.Uploaded;
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public DateTime UploadedAt { get; private set; }

    private IdentityDocument() { }

    public IdentityDocument(Guid id, Guid userId, string docType, string fileUrl, DateTime now)
    {
        Id = id; UserId = userId; DocType = docType; FileUrl = fileUrl; UploadedAt = now;
    }
}
