namespace SmartLiving.Domain.Entities;

public static class TechnicianAvailability
{
    public const string Available = "Available";
    public const string Busy = "Busy";
    public const string Off = "Off";

    public static readonly IReadOnlyList<string> All = [Available, Busy, Off];
}

/// <summary>
/// Technician in one owner's roster (FE-14), created when the technician accepts the owner's invitation and linked to their login.
/// One login can be in the rosters of several owners (at most one entry per owner). Name, phone, specialty and availability belong
/// to the technician and are kept the same on every entry; each owner keeps only the status. Entries added before invitations
/// worked this way may still have no login.
/// </summary>
public sealed class Technician
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? UserId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Specialty { get; private set; } = string.Empty;
    public decimal? Rating { get; private set; }
    public string Availability { get; private set; } = TechnicianAvailability.Available;
    public string Status { get; private set; } = ActiveStatus.Active;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Technician() { }

    public Technician(Guid id, Guid ownerId, Guid? userId, string fullName, string phone, string specialty, DateTime now)
    {
        Id = id; OwnerId = ownerId; UserId = userId; FullName = fullName; Phone = phone; Specialty = specialty;
        CreatedAt = now; UpdatedAt = now;
    }

    public bool IsActive => Status == ActiveStatus.Active;

    /// <summary>BR-33: active and currently accepting new work.</summary>
    public bool CanTakeNewAssignment => IsActive && Availability == TechnicianAvailability.Available;

    /// <summary>UC-67: the technician's own profile, copied to every entry; assignments reference the entry by id, so history is kept.</summary>
    public void UpdateInfo(string fullName, string phone, string specialty, DateTime now)
    {
        FullName = fullName; Phone = phone; Specialty = specialty;
        UpdatedAt = now;
    }

    /// <summary>Links the technician's own login once they accept an invitation (new login or an existing technician account).</summary>
    public void LinkAccount(Guid userId, DateTime now)
    {
        UserId = userId;
        UpdatedAt = now;
    }

    public void SetAvailability(string availability, DateTime now)
    {
        Availability = availability;
        UpdatedAt = now;
    }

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
}
