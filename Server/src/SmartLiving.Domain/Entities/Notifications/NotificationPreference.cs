namespace SmartLiving.Domain.Entities;

/// <summary>Per-user channel preferences by notification type (FE-19). Key: (UserId, Type).</summary>
public sealed class NotificationPreference
{
    public Guid UserId { get; private set; }
    public string Type { get; private set; } = NotificationType.System;
    public bool InApp { get; private set; } = true;
    public bool Push { get; private set; } = true;
    public bool Email { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private NotificationPreference() { }

    public NotificationPreference(Guid userId, string type, bool inApp, bool push, bool email, DateTime now)
    {
        UserId = userId; Type = type; InApp = inApp; Push = push; Email = email; UpdatedAt = now;
    }

    public void Update(bool inApp, bool push, bool email, DateTime now)
    {
        InApp = inApp; Push = push; Email = email; UpdatedAt = now;
    }
}
