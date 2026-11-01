namespace SmartLiving.Domain.Entities;

/// <summary>Invitation life cycle: Pending → Accepted | Revoked. Expiry is read from <see cref="TechnicianInvitation.ExpiresAt"/>.</summary>
public static class InvitationStatus
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Revoked = "Revoked";

    public static readonly IReadOnlyList<string> All = [Pending, Accepted, Revoked];
}

/// <summary>
/// Invitation an owner sends so that a technician of their roster creates their own SmartLiving login (FE-14). The owner never
/// sets or sees the password. Only the SHA-256 hash of the one-time token is stored. At most one pending invitation per technician.
/// </summary>
public sealed class TechnicianInvitation
{
    public Guid Id { get; private set; }
    public Guid TechnicianId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public string Status { get; private set; } = InvitationStatus.Pending;
    public DateTime ExpiresAt { get; private set; }
    public Guid InvitedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public Guid? AcceptedUserId { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private TechnicianInvitation() { }

    public TechnicianInvitation(Guid id, Guid technicianId, string email, string tokenHash, Guid invitedBy, DateTime now, TimeSpan lifetime)
    {
        Id = id; TechnicianId = technicianId; Email = email; TokenHash = tokenHash; InvitedBy = invitedBy;
        CreatedAt = now; ExpiresAt = now + lifetime;
    }

    /// <summary>Still pending and not expired.</summary>
    public bool IsUsable(DateTime now) => Status == InvitationStatus.Pending && ExpiresAt > now;

    public void Accept(Guid userId, DateTime now)
    {
        Status = InvitationStatus.Accepted;
        AcceptedUserId = userId;
        AcceptedAt = now;
    }

    /// <summary>Replaced by a new invitation, withdrawn by the owner, or the technician was deactivated or linked otherwise.</summary>
    public void Revoke(DateTime now)
    {
        Status = InvitationStatus.Revoked;
        RevokedAt = now;
    }
}
