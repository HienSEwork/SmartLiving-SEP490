using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Audit entries of the technician roster (BR-44), saved with the use case's own unit of work.</summary>
public sealed class TechnicianAuditService(IAuditLogRepository auditLogRepository, IHttpContextAccessor httpContextAccessor, TimeProvider clock)
{
    private const int MaxCorrelationIdLength = 64;

    public Task RecordAsync(string action, Technician technician, Guid? actorUserId, string? detail, CancellationToken cancellationToken) =>
        AddAsync(action, nameof(Technician), technician.Id, actorUserId, detail, cancellationToken);

    /// <summary>For an invitation that has no roster entry yet (the entry is created when the technician accepts).</summary>
    public Task RecordInvitationAsync(string action, TechnicianInvitation invitation, Guid? actorUserId, string? detail,
        CancellationToken cancellationToken) =>
        AddAsync(action, nameof(TechnicianInvitation), invitation.Id, actorUserId, detail, cancellationToken);

    private Task AddAsync(string action, string entityType, Guid entityId, Guid? actorUserId, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } trace ? trace[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        return auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actorUserId, action, entityType, entityId.ToString(),
            detail, http?.Connection.RemoteIpAddress?.ToString(), correlationId, clock.GetUtcNow().UtcDateTime), cancellationToken);
    }
}
