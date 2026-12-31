namespace SmartLiving.Domain.Entities;

public static class PublishStatus
{
    public const string Draft = "Draft";
    /// <summary>Waiting for the owner who invited the provider (FE-17) to confirm it before an administrator reviews it.</summary>
    public const string AwaitingSponsor = "AwaitingSponsor";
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
    /// <summary>The main category; <see cref="CategoryIds"/> has all of them.</summary>
    public Guid CategoryId { get; private set; }
    private readonly List<LocalServiceCategory> _otherCategories = [];
    public IReadOnlyCollection<LocalServiceCategory> OtherCategories => _otherCategories;
    public IReadOnlyList<Guid> CategoryIds => [CategoryId, .. _otherCategories.Select(c => c.CategoryId)];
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
    /// <summary>Address of this service; null when it uses the one stored on the provider profile.</summary>
    public string? Address { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    /// <summary>Owner who vouched for this version of the listing, when the provider was invited by an owner.</summary>
    public Guid? SponsorConfirmedBy { get; private set; }
    public DateTime? SponsorConfirmedAt { get; private set; }

    private LocalService() { }

    public void UpdateDetails(Guid categoryId, string name, string? description, decimal? priceFrom,
        decimal? priceTo, string? priceNote, string? openingHours, string? imageUrl,
        decimal? latitude, decimal? longitude, DateTime now, string? address = null)
    {
        var changed = CategoryId != categoryId || Name != name || Description != description
            || PriceFrom != priceFrom || PriceTo != priceTo || PriceNote != priceNote
            || OpeningHours != openingHours || ImageUrl != imageUrl || Latitude != latitude || Longitude != longitude || Address != address;
        CategoryId = categoryId; Name = name; Description = description; PriceFrom = priceFrom;
        PriceTo = priceTo; PriceNote = priceNote; OpeningHours = openingHours; ImageUrl = imageUrl;
        Latitude = latitude; Longitude = longitude; Address = address;
        if (changed && PublishStatus is Entities.PublishStatus.Published or Entities.PublishStatus.Unpublished)
            PublishStatus = Entities.PublishStatus.Pending;
        UpdatedAt = now;
    }

    /// <summary>Makes <paramref name="categoryIds"/> (at least one) the categories of the listing; a real change needs a new review.</summary>
    public void SetCategories(IReadOnlyList<Guid> categoryIds, DateTime now)
    {
        if (CategoryIds.ToHashSet().SetEquals(categoryIds)) return;
        if (!categoryIds.Contains(CategoryId)) CategoryId = categoryIds[0];
        _otherCategories.RemoveAll(c => c.CategoryId == CategoryId || !categoryIds.Contains(c.CategoryId));
        foreach (var id in categoryIds.Where(id => !CategoryIds.Contains(id)).ToList()) _otherCategories.Add(new LocalServiceCategory(id));
        if (PublishStatus is Entities.PublishStatus.Published or Entities.PublishStatus.Unpublished)
            PublishStatus = Entities.PublishStatus.Pending;
        UpdatedAt = now;
    }

    /// <summary>New photos are new content: a listing that was already approved goes back to review.</summary>
    public void PhotosChanged(DateTime now)
    {
        if (PublishStatus is Entities.PublishStatus.Published or Entities.PublishStatus.Unpublished)
            PublishStatus = Entities.PublishStatus.Pending;
        UpdatedAt = now;
    }

    public void Submit(DateTime now) { PublishStatus = Entities.PublishStatus.Pending; RejectReason = null; UpdatedAt = now; }

    /// <summary>Sends the listing to the sponsoring owner first; an earlier confirmation no longer applies to this version.</summary>
    public void AwaitSponsor(DateTime now)
    {
        PublishStatus = Entities.PublishStatus.AwaitingSponsor; RejectReason = null;
        SponsorConfirmedBy = null; SponsorConfirmedAt = null; UpdatedAt = now;
    }

    /// <summary>The sponsoring owner confirms the listing (it goes to the administrator) or declines it with a reason.</summary>
    public void SponsorReview(bool confirmed, string? reason, Guid ownerId, DateTime now)
    {
        if (confirmed) { PublishStatus = Entities.PublishStatus.Pending; SponsorConfirmedBy = ownerId; SponsorConfirmedAt = now; RejectReason = null; }
        else { PublishStatus = Entities.PublishStatus.Rejected; RejectReason = reason; }
        UpdatedAt = now;
    }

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
