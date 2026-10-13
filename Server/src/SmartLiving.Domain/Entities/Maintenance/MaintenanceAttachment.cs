namespace SmartLiving.Domain.Entities;

public static class AttachmentStage
{
    public const string Report = "Report";      // uploaded with the request
    public const string Before = "Before";      // technician, before repair
    public const string After = "After";        // technician, evidence of completion
}

/// <summary>Photo or file attached to a maintenance request (FE-10, FE-12).</summary>
public sealed class MaintenanceAttachment
{
    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    /// <summary>Timeline entry the photo was uploaded with (progress / completion); null for report photos.</summary>
    public Guid? EventId { get; private set; }
    public string Stage { get; private set; } = AttachmentStage.Report;
    public string FileUrl { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public Guid UploadedBy { get; private set; }
    public DateTime UploadedAt { get; private set; }

    private MaintenanceAttachment() { }

    public MaintenanceAttachment(Guid id, Guid requestId, string stage, string fileUrl, string contentType,
        Guid uploadedBy, DateTime now, Guid? eventId = null)
    {
        Id = id; RequestId = requestId; Stage = stage; FileUrl = fileUrl; ContentType = contentType;
        UploadedBy = uploadedBy; UploadedAt = now; EventId = eventId;
    }
}
