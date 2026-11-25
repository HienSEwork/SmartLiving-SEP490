using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-96 detail of one audit entry, with the actor resolved and the request correlation id. Read-only (BR-44).</summary>
public sealed record AuditLogDetailResponse(
    Guid Id,
    Guid? ActorUserId,
    string? ActorEmail,
    string? ActorName,
    string? ActorRole,
    string Action,
    string EntityName,
    string EntityId,
    string? Detail,
    string? IpAddress,
    string? CorrelationId,
    DateTime CreatedAt);

public sealed class GetAuditLogByIdHandler(SmartLivingDbContext context)
{
    /// <exception cref="BusinessException">NOT_FOUND for an unknown entry.</exception>
    public async Task<AuditLogDetailResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await (
                from log in context.Set<AuditLog>().AsNoTracking()
                where log.Id == id
                join user in context.Set<User>().AsNoTracking() on log.ActorUserId equals user.Id into actors
                from actor in actors.DefaultIfEmpty()
                select new AuditLogDetailResponse(log.Id, log.ActorUserId, actor != null ? actor.Email : null,
                    actor != null ? actor.DisplayName : null, actor != null ? actor.Role : null, log.Action, log.EntityName,
                    log.EntityId, log.Detail, log.IpAddress, log.CorrelationId, log.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
        return row ?? throw BusinessException.NotFound("audit log");
    }
}
