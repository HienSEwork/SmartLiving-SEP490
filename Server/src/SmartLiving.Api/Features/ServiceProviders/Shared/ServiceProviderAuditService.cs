using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Audit actions written by the provider profile review (UC-95, BR-44).</summary>
public static class ProviderAuditAction
{
    public const string Approved = "PROVIDER_APPROVED";
    public const string Rejected = "PROVIDER_REJECTED";
}

/// <summary>Audit entry and concurrency-safe save of a provider review decision (UC-95).</summary>
public sealed class ServiceProviderAuditService(
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor)
{
    private const int MaxCorrelationIdLength = 64;

    /// <summary>Adds an audit entry (BR-44) saved by <see cref="SaveAsync"/>, so it commits with the change.</summary>
    public Task AuditAsync(Guid actorId, string action, SmartLiving.Domain.Entities.ServiceProvider provider, string? detail, DateTime now, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var traceId = http?.TraceIdentifier;
        return auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actorId, action, nameof(SmartLiving.Domain.Entities.ServiceProvider), provider.Id.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(),
            traceId is { Length: > MaxCorrelationIdLength } ? traceId[..MaxCorrelationIdLength] : traceId, now), cancellationToken);
    }

    /// <summary>Commits; a profile whose status changed meanwhile (Status is a concurrency token) becomes 409.</summary>
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONCURRENCY_CONFLICT",
                "Hồ sơ nhà cung cấp vừa được người khác xử lý. Vui lòng tải lại và thử lại.");
        }
    }
}
