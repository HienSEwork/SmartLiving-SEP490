namespace SmartLiving.Domain.Entities;

public static class ReviewStatus
{
    public const string Visible = "Visible";
    public const string Hidden = "Hidden";
    /// <summary>The resident took the review back; posting again brings it back.</summary>
    public const string Withdrawn = "Withdrawn";
}

public static class ReviewReportStatus
{
    public const string Open = "Open";
    /// <summary>The administrator agreed with the provider: the review is hidden.</summary>
    public const string Upheld = "Upheld";
    /// <summary>The administrator kept the review visible.</summary>
    public const string Dismissed = "Dismissed";
}

public static class ContactChannel
{
    public const string Call = "Call";
    public const string Chat = "Chat";
}

/// <summary>A resident calling or chatting with a service through the app; it is the evidence needed to review it (FE-18).</summary>
public sealed class ServiceContact
{
    public Guid Id { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid UserId { get; private set; }
    public string Channel { get; private set; } = ContactChannel.Call;
    public DateTime CreatedAt { get; private set; }

    private ServiceContact() { }

    public ServiceContact(Guid id, Guid serviceId, Guid userId, string channel, DateTime now)
    {
        Id = id; ServiceId = serviceId; UserId = userId; Channel = channel; CreatedAt = now;
    }
}

/// <summary>One resident's rating and comment for a service, with the provider's single reply (FE-18).</summary>
public sealed class ServiceReview
{
    public Guid Id { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid UserId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public string Status { get; private set; } = ReviewStatus.Visible;
    public string? ReplyText { get; private set; }
    public DateTime? RepliedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private ServiceReview() { }

    public ServiceReview(Guid id, Guid serviceId, Guid userId, int rating, string? comment, DateTime now)
    {
        Id = id; ServiceId = serviceId; UserId = userId; Rating = rating; Comment = comment; CreatedAt = now; UpdatedAt = now;
    }

    public bool IsVisible => Status == ReviewStatus.Visible;

    public void Edit(int rating, string? comment, DateTime now)
    {
        Rating = rating; Comment = comment; UpdatedAt = now;
        if (Status == ReviewStatus.Withdrawn) Status = ReviewStatus.Visible;
    }

    public void Withdraw(DateTime now)
    {
        Status = ReviewStatus.Withdrawn; UpdatedAt = now;
    }

    public void Reply(string text, DateTime now)
    {
        ReplyText = text; RepliedAt = now; UpdatedAt = now;
    }

    public void Hide(DateTime now)
    {
        Status = ReviewStatus.Hidden; UpdatedAt = now;
    }
}

/// <summary>A provider's complaint that a review is false or abusive, decided by an administrator (FE-18).</summary>
public sealed class ReviewReport
{
    public Guid Id { get; private set; }
    public Guid ReviewId { get; private set; }
    public Guid ReportedBy { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = ReviewReportStatus.Open;
    public Guid? ResolvedBy { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? ResolveNote { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ReviewReport() { }

    public ReviewReport(Guid id, Guid reviewId, Guid reportedBy, string reason, DateTime now)
    {
        Id = id; ReviewId = reviewId; ReportedBy = reportedBy; Reason = reason; CreatedAt = now;
    }

    /// <summary>The decision and who made it stay on the report as its audit trail.</summary>
    public void Resolve(bool upheld, string note, Guid adminId, DateTime now)
    {
        Status = upheld ? ReviewReportStatus.Upheld : ReviewReportStatus.Dismissed;
        ResolvedBy = adminId; ResolvedAt = now; ResolveNote = note;
    }
}

/// <summary>A photo a resident attached to a review (FE-18); the file lives in private storage.</summary>
public sealed class ServiceReviewImage
{
    public Guid Id { get; private set; }
    public Guid ReviewId { get; private set; }
    public string FileUrl { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private ServiceReviewImage() { }

    public ServiceReviewImage(Guid id, Guid reviewId, string fileUrl, string contentType, DateTime now)
    {
        Id = id; ReviewId = reviewId; FileUrl = fileUrl; ContentType = contentType; CreatedAt = now;
    }
}
