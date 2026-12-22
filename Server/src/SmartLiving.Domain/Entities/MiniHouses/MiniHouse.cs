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

    public MiniHouse(Guid id, Guid ownerId, string name, string address, string? ward, string? district, string? city,
        decimal? latitude, decimal? longitude, string? description, DateTime now)
        : this(id, ownerId, name, address, ward, district, city, latitude, longitude, now)
    {
        Description = description;
    }

    /// <summary>
    /// BR-11: the approval covers the address on the documents. A Verified house moved to another address goes back to Draft,
    /// so the owner can add documents for the new address and submit it again. Returns true when that happened.
    /// </summary>
    public bool UpdateDetails(string name, string address, string? ward, string? district, string? city,
        decimal? latitude, decimal? longitude, string? description, DateTime now)
    {
        var approvalLost = VerificationStatus == Entities.VerificationStatus.Verified
                           && (Moved(Address, address) || Moved(Ward, ward) || Moved(City, city));
        if (approvalLost)
        {
            VerificationStatus = Entities.VerificationStatus.Draft;
            VerifiedBy = null;
            VerifiedAt = null;
        }
        Name = name;
        Address = address;
        Ward = ward;
        District = district;
        City = city;
        Latitude = latitude;
        Longitude = longitude;
        Description = description;
        UpdatedAt = now;
        return approvalLost;
    }

    /// <summary>Filling in a part that was empty, or changing only letter case, is not a move (the old district is only a note).</summary>
    private static bool Moved(string? before, string? after) =>
        !string.IsNullOrWhiteSpace(before) && !string.Equals(before.Trim(), after?.Trim(), StringComparison.OrdinalIgnoreCase);

    public void Deactivate(DateTime now)
    {
        Status = ActiveStatus.Inactive;
        UpdatedAt = now;
    }

    public void Activate(DateTime now)
    {
        Status = ActiveStatus.Active;
        UpdatedAt = now;
    }

    public void SubmitForVerification(DateTime now)
    {
        VerificationStatus = Entities.VerificationStatus.Pending;
        RejectReason = null;
        UpdatedAt = now;
    }

    public void ApproveVerification(Guid verifiedBy, DateTime now)
    {
        VerificationStatus = Entities.VerificationStatus.Verified;
        VerifiedBy = verifiedBy;
        VerifiedAt = now;
        RejectReason = null;
        UpdatedAt = now;
    }

    public void RejectVerification(Guid verifiedBy, string reason, DateTime now)
    {
        VerificationStatus = Entities.VerificationStatus.Rejected;
        VerifiedBy = verifiedBy;
        VerifiedAt = now;
        RejectReason = reason;
        UpdatedAt = now;
    }
}

