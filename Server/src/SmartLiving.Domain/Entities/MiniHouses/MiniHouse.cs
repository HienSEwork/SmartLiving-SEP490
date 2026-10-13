namespace SmartLiving.Domain.Entities;

public static class VerificationStatus
{
    public const string Draft = "Draft";
    public const string Pending = "Pending";
    public const string Verified = "Verified";
    public const string Rejected = "Rejected";
}

public static class ActiveStatus
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";
}

/// <summary>A property location owned by a Property Owner (FE-03).</summary>
public sealed class MiniHouse
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string? Ward { get; private set; }
    public string? District { get; private set; }
    public string? City { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public string? Description { get; private set; }
    public string VerificationStatus { get; private set; } = Entities.VerificationStatus.Draft;
    public string? RejectReason { get; private set; }
    public Guid? VerifiedBy { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public string Status { get; private set; } = ActiveStatus.Active;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private MiniHouse() { }

    public MiniHouse(Guid id, Guid ownerId, string name, string address, string? ward, string? district, string? city,
        decimal? latitude, decimal? longitude, DateTime now)
    {
        Id = id; OwnerId = ownerId; Name = name; Address = address; Ward = ward; District = district; City = city;
        Latitude = latitude; Longitude = longitude; CreatedAt = now; UpdatedAt = now;
    }
}
