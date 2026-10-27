namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-96 audit entry with the actor resolved to an email and name (null for system or anonymous events).</summary>
public sealed record AuditLogResponse(
    Guid Id,
    Guid? ActorUserId,
    string? ActorEmail,
    string? ActorName,
    string Action,
    string EntityName,
    string EntityId,
    string? Detail,
    string? IpAddress,
    DateTime CreatedAt);

public sealed record AuditLogPage(IReadOnlyList<AuditLogResponse> Items, int Page, int PageSize, int Total);
