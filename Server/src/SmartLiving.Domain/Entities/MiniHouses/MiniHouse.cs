using SmartLiving.Domain.Exceptions;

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

    /// <summary>BR-11: the administrator verified this address, so moving the house elsewhere needs a new review.</summary>
    public bool IsMovedBy(string address, string? ward, string? city) =>
        !Same(Address, address) || !Same(Ward, ward) || !Same(City, city);

    private static bool Same(string? a, string? b) => string.Equals(a ?? "", b ?? "", StringComparison.OrdinalIgnoreCase);

    /// <summary>An inactive Mini-House takes no review, contract or resident until it is reactivated (BR-12).</summary>
    public void EnsureActive()
    {
        if (Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "MINIHOUSE_INACTIVE",
                "Nhà trọ đang ngừng hoạt động. Hãy kích hoạt lại nhà trọ trước.");
        }
    }

    public void UpdateDetails(string name, string address, string? ward, string? district, string? city,
        decimal? latitude, decimal? longitude, string? description, DateTime now)
    {
        Name = name;
        Address = address;
        Ward = ward;
        District = district;
        City = city;
        Latitude = latitude;
        Longitude = longitude;
        Description = description;
        UpdatedAt = now;
    }

    /// <summary>Closes the house. A file still waiting for review is withdrawn, so it leaves the administrator's queue.</summary>
    public void Deactivate(DateTime now)
    {
        if (VerificationStatus == Entities.VerificationStatus.Pending)
        {
            ResetVerification(now);
        }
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

    /// <summary>Back to Draft: the documents stay, the owner submits again.</summary>
    public void ResetVerification(DateTime now)
    {
        VerificationStatus = Entities.VerificationStatus.Draft;
        VerifiedBy = null;
        VerifiedAt = null;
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

