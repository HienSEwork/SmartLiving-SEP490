namespace SmartLiving.DAL.Models;

public static class TechnicianAvailability
{
    public const string Available = "Available";
    public const string Busy = "Busy";
    public const string Off = "Off";
}

/// <summary>Technician in an owner's roster, optionally linked to a login (FE-14).</summary>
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
}
