namespace SmartLiving.Domain.Entities;

/// <summary>A person managed by an owner; optionally linked to a user account (FE-05).</summary>
public sealed class Resident
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    /// <summary>The app account that may see this tenancy; set only after the account holder accepted the link.</summary>
    public Guid? UserId { get; private set; }

    /// <summary>An account the owner asked to link, waiting for its holder to accept (BR-05, BR-09).</summary>
    public Guid? PendingUserId { get; private set; }
    public DateTime? LinkRequestedAt { get; private set; }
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
    public void UpdateDetails(string fullName, string identityNo, string? phone, string? email,
        DateOnly? dateOfBirth, string? gender, string? hometownAddress, string? emergencyContactName,
        string? emergencyContactPhone, DateTime now)
    {
        FullName = fullName; IdentityNo = identityNo; Phone = phone; Email = email;
        DateOfBirth = dateOfBirth; Gender = gender; HometownAddress = hometownAddress;
        EmergencyContactName = emergencyContactName; EmergencyContactPhone = emergencyContactPhone;
        UpdatedAt = now;
    }

    /// <summary>The contact address was the mistyped sign-in email: it is corrected together with the sign-in.</summary>
    public void CorrectEmail(string email, DateTime now)
    {
        Email = email;
        UpdatedAt = now;
    }

    /// <summary>
    /// The owner names the app account of this resident. A new account is only proposed: it gets access after its
    /// holder accepts (<see cref="AcceptAccountLink"/>). Naming no account removes the link. Returns true when a new
    /// request was made, so the account holder can be told.
    /// </summary>
    public bool RequestAccountLink(Guid? accountId, DateTime now)
    {
        if (accountId == UserId && accountId is not null)
        {
            PendingUserId = null; LinkRequestedAt = null;
            return false;
        }
        if (accountId == PendingUserId && accountId is not null)
        {
            return false;
        }
        UserId = null;
        PendingUserId = accountId;
        LinkRequestedAt = accountId is null ? null : now;
        UpdatedAt = now;
        return accountId is not null;
    }

    /// <summary>
    /// UC-21: the account was just created for this resident, so there is no earlier holder to ask; it is linked at once.
    /// </summary>
    public void LinkCreatedAccount(Guid accountId, DateTime now)
    {
        UserId = accountId;
        PendingUserId = null; LinkRequestedAt = null;
        UpdatedAt = now;
    }

    /// <summary>The account holder agreed: the account now sees this tenancy and the owner its identity documents.</summary>
    public void AcceptAccountLink(DateTime now)
    {
        UserId = PendingUserId;
        PendingUserId = null; LinkRequestedAt = null;
        UpdatedAt = now;
    }

    /// <summary>The account holder refused the request, or removed a link they had accepted.</summary>
    public void RemoveAccountLink(DateTime now)
    {
        UserId = null;
        PendingUserId = null; LinkRequestedAt = null;
        UpdatedAt = now;
    }

    /// <summary>
    /// UC-24: removal keeps the record (and its history) and marks it Inactive (BR-17). An accepted account stays linked,
    /// so the former tenant still sees their own bills; a request nobody answered ends with the tenancy.
    /// </summary>
    public void Deactivate(DateTime now)
    {
        Status = ActiveStatus.Inactive;
        PendingUserId = null; LinkRequestedAt = null;
        UpdatedAt = now;
    }

    /// <summary>A former tenant added again: the same record comes back so earlier stays and contracts stay together.</summary>
    public void Reactivate(DateTime now)
    {
        Status = ActiveStatus.Active;
        UpdatedAt = now;
    }
}
