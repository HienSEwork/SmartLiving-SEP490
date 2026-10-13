namespace SmartLiving.Domain.Entities;

/// <summary>Append-only record of a sensitive action (FE-20, BR-44).</summary>
public sealed class AuditLog
{
    public Guid Id { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? Detail { get; private set; }
    public string? IpAddress { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AuditLog() { }

    public AuditLog(Guid id, Guid? actorUserId, string action, string entityName, string entityId,
        string? detail, string? ipAddress, string? correlationId, DateTime now)
    {
        Id = id; ActorUserId = actorUserId; Action = action; EntityName = entityName; EntityId = entityId;
        Detail = detail; IpAddress = ipAddress; CorrelationId = correlationId; CreatedAt = now;
    }
}
