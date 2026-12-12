namespace SmartLiving.Domain.Entities;

/// <summary>Invitation life cycle: Pending → Accepted | Declined | Revoked. Expiry is read from <see cref="TechnicianInvitation.ExpiresAt"/>.</summary>
public static class InvitationStatus
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Declined = "Declined";
    public const string Revoked = "Revoked";

    public static readonly IReadOnlyList<string> All = [Pending, Accepted, Declined, Revoked];
}

/// <summary>
/// Invitation an owner sends to an email to add a technician to their roster (FE-14). A new technician opens the emailed one-time
/// link and creates the login with their own name, phone, specialty and password (only the SHA-256 hash of the token is stored).
/// A technician who already has an account accepts or declines it after signing in, so one account can work for several owners.
/// The roster entry is created on acceptance from the technician's own profile. <see cref="TechnicianId"/> is set up front only
/// for an entry added before invitations worked this way (still without a login). At most one pending invitation per owner and email.
/// </summary>
public sealed class TechnicianInvitation
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? TechnicianId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public string Status { get; private set; } = InvitationStatus.Pending;
    public DateTime ExpiresAt { get; private set; }
    public Guid InvitedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public Guid? AcceptedUserId { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime? DeclinedAt { get; private set; }

    private TechnicianInvitation() { }

    public TechnicianInvitation(Guid id, Guid ownerId, Guid? technicianId, string email, string tokenHash, Guid invitedBy, DateTime now,
        TimeSpan lifetime)
    {
        Id = id; OwnerId = ownerId; TechnicianId = technicianId; Email = email; TokenHash = tokenHash; InvitedBy = invitedBy;
        CreatedAt = now; ExpiresAt = now + lifetime;
    }

    /// <summary>Still pending and not expired.</summary>
    public bool IsUsable(DateTime now) => Status == InvitationStatus.Pending && ExpiresAt > now;

    /// <summary>Records the login that accepted and the roster entry it joined (created now, or the old entry it was sent for).</summary>
    public void Accept(Guid userId, Guid technicianId, DateTime now)
    {
        TechnicianId = technicianId;
        Status = InvitationStatus.Accepted;
        AcceptedUserId = userId;
        AcceptedAt = now;
    }

    /// <summary>The signed-in technician turned the invitation down; the owner can invite again later.</summary>
    public void Decline(DateTime now)
    {
        Status = InvitationStatus.Declined;
        DeclinedAt = now;
    }

    /// <summary>Replaced by a new invitation, withdrawn by the owner, or the technician was deactivated or linked otherwise.</summary>
    public void Revoke(DateTime now)
    {
        Status = InvitationStatus.Revoked;
        RevokedAt = now;
    }
}
