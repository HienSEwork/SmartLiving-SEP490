namespace SmartLiving.Domain.Entities;

/// <summary>A person managed by an owner; optionally linked to a user account (FE-05).</summary>
public sealed class Resident
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? UserId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string IdentityNo { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string? Gender { get; private set; }
    public string? HometownAddress { get; private set; }
    public string? EmergencyContactName { get; private set; }
    public string? EmergencyContactPhone { get; private set; }
    public string Status { get; private set; } = ActiveStatus.Active;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Resident() { }

    public Resident(Guid id, Guid ownerId, Guid? userId, string fullName, string identityNo, string? phone,
        string? email, DateOnly? dateOfBirth, DateTime now)
    {
        Id = id; OwnerId = ownerId; UserId = userId; FullName = fullName; IdentityNo = identityNo;
        Phone = phone; Email = email; DateOfBirth = dateOfBirth; CreatedAt = now; UpdatedAt = now;
    }
}
