namespace SmartLiving.DAL.Models;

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
    public string PublishStatus { get; private set; } = Models.PublishStatus.Draft;
    public bool IsActive { get; private set; } = true;
    public DateTime? PublishedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private LocalService() { }

    public LocalService(Guid id, Guid providerId, Guid categoryId, string name, string? description,
        decimal? priceFrom, decimal? priceTo, string? openingHours, DateTime now)
    {
        Id = id; ProviderId = providerId; CategoryId = categoryId; Name = name; Description = description;
        PriceFrom = priceFrom; PriceTo = priceTo; OpeningHours = openingHours; CreatedAt = now; UpdatedAt = now;
    }
}
