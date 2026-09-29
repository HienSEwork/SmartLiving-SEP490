namespace SmartLiving.DAL.Models;

public static class ProviderStatus
{
    public const string Draft = "Draft";
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Suspended = "Suspended";
}

/// <summary>Local business profile with location and verification status (FE-17). One profile per user.</summary>
public sealed class ServiceProvider
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string BusinessName { get; private set; } = string.Empty;
    public string? TaxCode { get; private set; }
    public string Phone { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public string? Description { get; private set; }
    public string? LogoUrl { get; private set; }
    public string Status { get; private set; } = ProviderStatus.Draft;
    public string? RejectReason { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private ServiceProvider() { }

    public ServiceProvider(Guid id, Guid userId, string businessName, string phone, string address,
        decimal? latitude, decimal? longitude, DateTime now)
    {
        Id = id; UserId = userId; BusinessName = businessName; Phone = phone; Address = address;
        Latitude = latitude; Longitude = longitude; CreatedAt = now; UpdatedAt = now;
    }
}
