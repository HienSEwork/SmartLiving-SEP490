namespace SmartLiving.Domain.Entities;

public static class NotificationType
{
    public const string Maintenance = "Maintenance";
    public const string Bill = "Bill";
    public const string Payment = "Payment";
    public const string Contract = "Contract";
    public const string Announcement = "Announcement";
    public const string System = "System";
}

/// <summary>In-app notification addressed to a user (FE-19).</summary>
public sealed class AppNotification
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Type { get; private set; } = NotificationType.System;
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? ReferenceType { get; private set; }
    public Guid? ReferenceId { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AppNotification() { }

    public AppNotification(Guid id, Guid userId, string type, string title, string content,
        string? referenceType, Guid? referenceId, DateTime now)
    {
        Id = id; UserId = userId; Type = type; Title = title; Content = content;
        ReferenceType = referenceType; ReferenceId = referenceId; CreatedAt = now;
    }

    public void MarkRead(DateTime now)
    {
        IsRead = true;
        ReadAt ??= now;
    }
}
