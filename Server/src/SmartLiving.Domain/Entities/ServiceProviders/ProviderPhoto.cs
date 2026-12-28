namespace SmartLiving.Domain.Entities;

public static class ProviderPhotoKind
{
    /// <summary>The shop front with its sign, so a resident can recognise the place from the street.</summary>
    public const string Storefront = "Storefront";
    /// <summary>Close-up of the sign, counter or products, so a resident can find the exact spot.</summary>
    public const string Closeup = "Closeup";
}

/// <summary>A photo of the business that proves it exists; administrators check it before approval and residents see it once approved (FE-17).</summary>
public sealed class ProviderPhoto
{
    public Guid Id { get; private set; }
    public Guid ProviderId { get; private set; }
    public string Kind { get; private set; } = ProviderPhotoKind.Storefront;
    public string FileUrl { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private ProviderPhoto() { }

    public ProviderPhoto(Guid id, Guid providerId, string kind, string fileUrl, string contentType, DateTime now)
    {
        Id = id; ProviderId = providerId; Kind = kind; FileUrl = fileUrl; ContentType = contentType; CreatedAt = now;
    }
}
