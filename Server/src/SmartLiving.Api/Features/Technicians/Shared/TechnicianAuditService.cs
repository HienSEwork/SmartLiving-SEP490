using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Audit entries of the technician roster (BR-44), saved with the use case's own unit of work.</summary>
public sealed class TechnicianAuditService(IAuditLogRepository auditLogRepository, IHttpContextAccessor httpContextAccessor, TimeProvider clock)
{
    private const int MaxCorrelationIdLength = 64;

    public Task RecordAsync(string action, Technician technician, Guid? actorUserId, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } trace ? trace[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        return auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actorUserId, action, nameof(Technician), technician.Id.ToString(),
            detail, http?.Connection.RemoteIpAddress?.ToString(), correlationId, clock.GetUtcNow().UtcDateTime), cancellationToken);
    }
}
