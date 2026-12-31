namespace SmartLiving.Domain.Entities;

public static class UserStatus
{
    public const string Unverified = "UNVERIFIED";
    public const string Active = "ACTIVE";
    public const string Locked = "LOCKED";
}

public static class UserRoles
{
    public const string Resident = "RESIDENT";
    public const string Owner = "OWNER";
    public const string Technician = "TECHNICIAN";
    public const string Provider = "PROVIDER";
    public const string Admin = "ADMIN";

    /// <summary>
    /// Roles a guest may choose when self-registering. Residents get their account from their owner, technicians are
    /// invited by owners and administrators are provisioned.
    /// </summary>
    public static readonly IReadOnlySet<string> SelfRegistrable = new HashSet<string> { Owner, Provider };
}

public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string Role { get; private set; } = UserRoles.Resident;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Status { get; private set; } = UserStatus.Unverified;
    public DateTime? EmailVerifiedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime? LockedAt { get; private set; }
    public string? LockReason { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockoutEndsAt { get; private set; }
    /// <summary>
    /// True while the password is the temporary one handed to an owner who created the account (UC-21). The holder has
    /// to replace it before using anything else.
    /// </summary>
    public bool MustChangePassword { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private User() { }

    public User(Guid id, string email, string displayName, string? phone, string role,
        string passwordHash, string status, DateTime now)
    {
        Id = id;
        Email = NormalizeEmail(email);
        DisplayName = displayName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        Role = role;
        PasswordHash = passwordHash;
        Status = status;
        CreatedAt = now;
        UpdatedAt = now;
        if (status == UserStatus.Active)
        {
            EmailVerifiedAt = now;
        }
    }

    public bool IsActive => Status == UserStatus.Active;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>BR-02: the account becomes Active only after the email OTP is verified.</summary>
    public void MarkEmailVerified(DateTime now)
    {
        if (Status == UserStatus.Unverified)
        {
            Status = UserStatus.Active;
        }
        EmailVerifiedAt ??= now;
        UpdatedAt = now;
    }

    /// <summary>Sign-up repeated for an email that never finished verification: the new details replace the old ones.</summary>
    public void ReplaceUnverifiedRegistration(string displayName, string? phone, string role, string passwordHash, DateTime now)
    {
        DisplayName = displayName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        Role = role;
        PasswordHash = passwordHash;
        UpdatedAt = now;
    }

    /// <summary>A password the holder chose themselves (change or reset): a temporary one is over.</summary>
    public void ChangePasswordHash(string passwordHash, DateTime now)
    {
        PasswordHash = passwordHash;
        MustChangePassword = false;
        UpdatedAt = now;
    }

    /// <summary>UC-21: an account created for someone else starts with a temporary password.</summary>
    public void RequirePasswordChange() => MustChangePassword = true;

    /// <summary>
    /// UC-23: a new temporary password (and a corrected sign-in email) for an account its holder has not taken over yet.
    /// Once they chose their own password nobody else can change either.
    /// </summary>
    public void ReissueTemporaryPassword(string email, string passwordHash, DateTime now)
    {
        if (!MustChangePassword)
        {
            throw new InvalidOperationException("Only an account still on its temporary password can be issued again.");
        }
        Email = NormalizeEmail(email);
        PasswordHash = passwordHash;
        ResetFailedLogins();
        UpdatedAt = now;
    }

    public void RecordLogin(DateTime now)
    {
        LastLoginAt = now;
        ResetFailedLogins();
    }

    /// <summary>Temporary lockout after too many wrong passwords (separate from the administrator lock).</summary>
    public bool IsTemporarilyLocked(DateTime now) => LockoutEndsAt is { } until && until > now;

    /// <summary>Counts a wrong password; once <paramref name="maxAttempts"/> is reached the account is locked for <paramref name="lockoutDuration"/>.</summary>
    public void RegisterFailedLogin(DateTime now, int maxAttempts, TimeSpan lockoutDuration)
    {
        if (LockoutEndsAt is { } until && until <= now)
        {
            FailedLoginAttempts = 0;        // the previous lockout has run out: start counting again
            LockoutEndsAt = null;
        }
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= maxAttempts)
        {
            LockoutEndsAt = now.Add(lockoutDuration);
        }
    }

    public void ResetFailedLogins()
    {
        FailedLoginAttempts = 0;
        LockoutEndsAt = null;
    }

    /// <summary>UC-08 Update Profile: display name and phone live on the account (also returned by auth).</summary>
    public void UpdateContact(string displayName, string? phone, DateTime now)
    {
        DisplayName = displayName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        UpdatedAt = now;
    }

    /// <summary>UC-93: an administrator locks the account; existing sessions are revoked by the caller.</summary>
    public void Lock(string reason, DateTime now)
    {
        Status = UserStatus.Locked;
        LockedAt = now;
        LockReason = reason.Trim();
        UpdatedAt = now;
    }

    /// <summary>UC-94: an administrator moves the account to another built-in role; sessions are revoked by the caller.</summary>
    public void ChangeRole(string role, DateTime now)
    {
        Role = role;
        UpdatedAt = now;
    }

    public void Unlock(DateTime now)
    {
        Status = EmailVerifiedAt is null ? UserStatus.Unverified : UserStatus.Active;
        LockedAt = null;
        LockReason = null;
        UpdatedAt = now;
    }
}
