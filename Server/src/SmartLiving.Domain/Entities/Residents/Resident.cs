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
        string? email, DateOnly? dateOfBirth, DateTime now, string? gender = null, string? hometownAddress = null,
        string? emergencyContactName = null, string? emergencyContactPhone = null)
    {
        Id = id; OwnerId = ownerId; UserId = userId; FullName = fullName; IdentityNo = identityNo;
        Phone = phone; Email = email; DateOfBirth = dateOfBirth; CreatedAt = now; UpdatedAt = now;
        Gender = gender; HometownAddress = hometownAddress;
        EmergencyContactName = emergencyContactName; EmergencyContactPhone = emergencyContactPhone;
    }

    /// <summary>UC-23: personal details; occupancy and contract links are not touched here.</summary>
    public void UpdateDetails(Guid? userId, string fullName, string identityNo, string? phone, string? email,
        DateOnly? dateOfBirth, string? gender, string? hometownAddress, string? emergencyContactName,
        string? emergencyContactPhone, DateTime now)
    {
        UserId = userId; FullName = fullName; IdentityNo = identityNo; Phone = phone; Email = email;
        DateOfBirth = dateOfBirth; Gender = gender; HometownAddress = hometownAddress;
        EmergencyContactName = emergencyContactName; EmergencyContactPhone = emergencyContactPhone;
        UpdatedAt = now;
    }

    /// <summary>UC-24: removal keeps the record (and its history) and marks it Inactive (BR-17).</summary>
    public void Deactivate(DateTime now)
    {
        Status = ActiveStatus.Inactive;
        UpdatedAt = now;
    }

    /// <summary>A former tenant added again: the same record comes back so earlier stays and contracts stay together.</summary>
    public void Reactivate(DateTime now)
    {
        Status = ActiveStatus.Active;
        UpdatedAt = now;
    }
}
