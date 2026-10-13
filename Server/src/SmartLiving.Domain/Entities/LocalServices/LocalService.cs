namespace SmartLiving.Domain.Entities;

public static class PublishStatus
{
    public const string Draft = "Draft";
    public const string Pending = "Pending";
    public const string Published = "Published";
    public const string Unpublished = "Unpublished";
    public const string Rejected = "Rejected";
}

/// <summary>A service listing owned by a provider (FE-18).</summary>
public sealed class LocalService
{
    public Guid Id { get; private set; }
    public Guid ProviderId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal? PriceFrom { get; private set; }
    public decimal? PriceTo { get; private set; }
    public string? PriceNote { get; private set; }
    public string? OpeningHours { get; private set; }
    public string? ImageUrl { get; private set; }
    public string PublishStatus { get; private set; } = Entities.PublishStatus.Draft;
    public bool IsActive { get; private set; } = true;
    public DateTime? PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public string? RejectReason { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }

    private LocalService() { }

    public void UpdateDetails(Guid categoryId, string name, string? description, decimal? priceFrom,
        decimal? priceTo, string? priceNote, string? openingHours, string? imageUrl,
        decimal? latitude, decimal? longitude, DateTime now)
    {
        var changed = CategoryId != categoryId || Name != name || Description != description
            || PriceFrom != priceFrom || PriceTo != priceTo || PriceNote != priceNote
            || OpeningHours != openingHours || ImageUrl != imageUrl || Latitude != latitude || Longitude != longitude;
        CategoryId = categoryId; Name = name; Description = description; PriceFrom = priceFrom;
        PriceTo = priceTo; PriceNote = priceNote; OpeningHours = openingHours; ImageUrl = imageUrl;
        Latitude = latitude; Longitude = longitude;
        if (changed && PublishStatus is Entities.PublishStatus.Published or Entities.PublishStatus.Unpublished)
            PublishStatus = Entities.PublishStatus.Pending;
        UpdatedAt = now;
    }

    public void Submit(DateTime now) { PublishStatus = Entities.PublishStatus.Pending; RejectReason = null; UpdatedAt = now; }

    public void Review(bool approved, string? reason, Guid reviewerId, DateTime now)
    {
        PublishStatus = approved ? Entities.PublishStatus.Unpublished : Entities.PublishStatus.Rejected;
        RejectReason = reason; ReviewedBy = reviewerId; ReviewedAt = now; UpdatedAt = now;
    }

    public void SetPublished(bool published, DateTime now)
    {
        PublishStatus = published ? Entities.PublishStatus.Published : Entities.PublishStatus.Unpublished;
        if (published) PublishedAt = now;
        UpdatedAt = now;
    }

    public LocalService(Guid id, Guid providerId, Guid categoryId, string name, string? description,
        decimal? priceFrom, decimal? priceTo, string? openingHours, DateTime now)
    {
        Id = id; ProviderId = providerId; CategoryId = categoryId; Name = name; Description = description;
        PriceFrom = priceFrom; PriceTo = priceTo; OpeningHours = openingHours; CreatedAt = now; UpdatedAt = now;
    }
}
