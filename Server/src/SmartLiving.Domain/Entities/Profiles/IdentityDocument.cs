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

/// <summary>
/// Private identity file used for contract verification (FE-02, FE-22). A resident's first ID card is accepted as
/// uploaded; every later ID card replaces an identity the owner already knows, so it <see cref="RequiresReview"/> and
/// stays pending until the managing owner verifies or rejects it.
/// </summary>
public sealed class IdentityDocument
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string DocType { get; private set; } = IdentityDocumentType.IdCard;
    public string FileUrl { get; private set; } = string.Empty;
    public string Status { get; private set; } = IdentityDocumentStatus.Uploaded;
    /// <summary>True for a replacement ID card that the managing owner has to verify.</summary>
    public bool RequiresReview { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? RejectReason { get; private set; }
    public DateTime UploadedAt { get; private set; }

    private IdentityDocument() { }

    public IdentityDocument(Guid id, Guid userId, string docType, string fileUrl, DateTime now, bool requiresReview = false)
    {
        Id = id; UserId = userId; DocType = docType; FileUrl = fileUrl; UploadedAt = now; RequiresReview = requiresReview;
    }

    /// <summary>Waiting for the owner's decision.</summary>
    public bool IsPendingReview => RequiresReview && Status == IdentityDocumentStatus.Uploaded;

    /// <summary>The owner checked the new ID card against the resident's previous one.</summary>
    public void Verify(Guid ownerId, DateTime now)
    {
        Status = IdentityDocumentStatus.Reviewed; ReviewedBy = ownerId; ReviewedAt = now; RejectReason = null;
    }

    /// <summary>The owner refused the new ID card; the resident can upload another one.</summary>
    public void Reject(Guid ownerId, string reason, DateTime now)
    {
        Status = IdentityDocumentStatus.Rejected; ReviewedBy = ownerId; ReviewedAt = now; RejectReason = reason;
    }
}
