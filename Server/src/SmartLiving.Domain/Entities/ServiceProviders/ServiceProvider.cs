namespace SmartLiving.Domain.Entities;

public static class ProviderStatus
{
    public const string Draft = "Draft";
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    /// <summary>Paused by the provider; the provider can resume it.</summary>
    public const string Inactive = "Inactive";
    /// <summary>Suspended by an administrator with a recorded reason.</summary>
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
    public string? OperatingHours { get; private set; }
    public string? LogoUrl { get; private set; }
    public string Status { get; private set; } = ProviderStatus.Draft;
    public string? RejectReason { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? SuspendReason { get; private set; }
    public Guid? SuspendedBy { get; private set; }
    public DateTime? SuspendedAt { get; private set; }
    /// <summary>Administrator or owner whose invitation code created this profile; null for profiles created before invitations.</summary>
    public Guid? InvitedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private ServiceProvider() { }

    public ServiceProvider(Guid id, Guid userId, string businessName, string phone, string address,
        decimal? latitude, decimal? longitude, DateTime now)
    {
        Id = id; UserId = userId; BusinessName = businessName; Phone = phone; Address = address;
        Latitude = latitude; Longitude = longitude; CreatedAt = now; UpdatedAt = now;
    }

    public void UpdateProfile(string businessName, string phone, string address, decimal? latitude,
        decimal? longitude, string? description, string? operatingHours, DateTime now)
    {
        var materialChange = BusinessName != businessName || Phone != phone || Address != address
            || Latitude != latitude || Longitude != longitude || Description != description || OperatingHours != operatingHours;
        BusinessName = businessName; Phone = phone; Address = address;
        Latitude = latitude; Longitude = longitude; Description = description; OperatingHours = operatingHours; UpdatedAt = now;
        // A paused profile was approved too: changing it means it must be reviewed again before it is public.
        if (materialChange && Status is ProviderStatus.Approved or ProviderStatus.Inactive)
        {
            Status = ProviderStatus.Pending;
            ReviewedBy = null; ReviewedAt = null; RejectReason = null;
        }
    }

    /// <summary>Records who vouched for this business through an invitation code.</summary>
    /// <summary>Marks the profile as edited without changing its fields (new photos).</summary>
    public void Touch(DateTime now) => UpdatedAt = now;

    public void SetInviter(Guid inviterId) => InvitedBy = inviterId;

    public void SubmitForReview(DateTime now)
    {
        Status = ProviderStatus.Pending; RejectReason = null;
        ReviewedBy = null; ReviewedAt = null; UpdatedAt = now;
    }

    /// <summary>The provider pauses an approved profile; it stays approved content and can be resumed.</summary>
    public void Pause(DateTime now)
    {
        Status = ProviderStatus.Inactive; UpdatedAt = now;
    }

    /// <summary>The provider resumes a paused profile without a new review, as its content has not changed.</summary>
    public void Resume(DateTime now)
    {
        Status = ProviderStatus.Approved; UpdatedAt = now;
    }

    /// <summary>An administrator suspends the profile; only an administrator can lift this.</summary>
    public void Suspend(string reason, Guid administratorId, DateTime now)
    {
        Status = ProviderStatus.Suspended; SuspendReason = reason; SuspendedBy = administratorId; SuspendedAt = now; UpdatedAt = now;
    }

    /// <summary>
    /// An administrator lifts a suspension. The profile returns to Draft so the provider corrects it and submits it
    /// again through every review check; the suspension fields are kept as history.
    /// </summary>
    public void LiftSuspension(DateTime now)
    {
        Status = ProviderStatus.Draft; RejectReason = null; ReviewedBy = null; ReviewedAt = null; UpdatedAt = now;
    }

    public void Review(bool approved, string? reason, Guid reviewerId, DateTime now)
    {
        Status = approved ? ProviderStatus.Approved : ProviderStatus.Rejected;
        RejectReason = approved ? null : reason;
        ReviewedBy = reviewerId; ReviewedAt = now; UpdatedAt = now;
    }
}
