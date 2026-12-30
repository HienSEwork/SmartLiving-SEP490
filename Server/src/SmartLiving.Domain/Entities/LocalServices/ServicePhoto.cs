namespace SmartLiving.Domain.Entities;

/// <summary>
/// A photo of one service (FE-18), separate from the photos that prove the shop exists (FE-17).
/// It is uploaded first and belongs to a service only once the provider saves that service.
/// </summary>
public sealed class ServicePhoto
{
    public Guid Id { get; private set; }
    public Guid ProviderId { get; private set; }
    public Guid? ServiceId { get; private set; }
    public int SortOrder { get; private set; }
    public string FileUrl { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private ServicePhoto() { }

    public ServicePhoto(Guid id, Guid providerId, string fileUrl, string contentType, DateTime now)
    {
        Id = id; ProviderId = providerId; FileUrl = fileUrl; ContentType = contentType; CreatedAt = now;
    }

    public void Attach(Guid serviceId, int sortOrder) { ServiceId = serviceId; SortOrder = sortOrder; }
}
