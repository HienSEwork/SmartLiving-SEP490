namespace SmartLiving.Domain.Entities;

/// <summary>
/// One-time code an administrator, or an owner with a verified Mini-House, gives a local business so it can create a service
/// provider profile (FE-17). The inviter vouches for the business; the profile records who invited it. Statuses reuse
/// <see cref="InvitationStatus"/>: Pending → Accepted (used) | Revoked. Expiry is read from <see cref="ExpiresAt"/>.
/// </summary>
public sealed class ProviderInvitation
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public Guid InvitedBy { get; private set; }
    public string? Note { get; private set; }
    public string Status { get; private set; } = InvitationStatus.Pending;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public Guid? UsedByProviderId { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private ProviderInvitation() { }

    public ProviderInvitation(Guid id, string code, Guid invitedBy, string? note, DateTime now, TimeSpan lifetime)
    {
        Id = id; Code = code; InvitedBy = invitedBy; Note = note; CreatedAt = now; ExpiresAt = now + lifetime;
    }

    /// <summary>Still pending and not expired.</summary>
    public bool IsUsable(DateTime now) => Status == InvitationStatus.Pending && ExpiresAt > now;

    public void Use(Guid providerId, DateTime now)
    {
        Status = InvitationStatus.Accepted; UsedByProviderId = providerId; UsedAt = now;
    }
}
