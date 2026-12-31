using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Common;

/// <summary>Queues an audit entry of the current request; it is saved with the caller's unit of work (BR-44).</summary>
public sealed class AuditTrail(IAuditLogRepository auditLogs, IHttpContextAccessor httpContextAccessor, TimeProvider clock)
{
    private const int MaxCorrelationLength = 64;
    private DateTime _last;

    public Task AddAsync(string action, string entityName, Guid entityId, string? detail, Guid? actorId, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var traceId = http?.TraceIdentifier;
        // Entries of one request keep their order when they are read back by time.
        var now = clock.GetUtcNow().UtcDateTime;
        _last = now > _last ? now : _last.AddTicks(10);
        return auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), actorId, action, entityName, entityId.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(),
            traceId is { Length: > MaxCorrelationLength } ? traceId[..MaxCorrelationLength] : traceId,
            _last), cancellationToken);
    }
}
