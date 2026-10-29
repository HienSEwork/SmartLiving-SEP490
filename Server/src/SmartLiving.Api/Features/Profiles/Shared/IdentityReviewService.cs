using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>Audit actions of the ID card review (AuditLogs.Action).</summary>
public static class IdentityReviewAction
{
    public const string Verify = "VerifyIdentityDocument";
    public const string Reject = "RejectIdentityDocument";
}

/// <summary>
/// FE-02 ID card review shared by the use cases: the owner's access to a resident's documents (BR-05, BR-09) and the
/// notifications, which are sent after the change is committed and never undo it (CR12).
/// </summary>
public sealed partial class IdentityReviewService(
    IIdentityDocumentRepository documents,
    IAuditLogRepository auditLogs,
    INotificationService notifications,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock,
    ILogger<IdentityReviewService> logger)
{
    public const string ReferenceType = "IdentityDocument";
    public const int MinRejectReasonLength = 5;
    public const int MaxRejectReasonLength = 300;
    private const int MaxCorrelationIdLength = 64;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>A document of a resident the owner manages; anything else is reported as not found (BR-09).</summary>
    public async Task<IdentityDocument> GetManagedAsync(Guid ownerId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await documents.GetByIdAsync(documentId, cancellationToken);
        if (document is null || !await documents.IsManagedByAsync(ownerId, document.UserId, cancellationToken))
        {
            throw BusinessException.NotFound("identity document");
        }
        return document;
    }

    /// <summary>A pending replacement ID card of one of the owner's residents.</summary>
    public async Task<IdentityDocument> GetPendingAsync(Guid ownerId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await GetManagedAsync(ownerId, documentId, cancellationToken);
        return document.IsPendingReview
            ? document
            : throw new BusinessException(ErrorKind.Conflict, "IDENTITY_NOT_PENDING", "Giấy tờ này không còn chờ xác minh.");
    }

    public Task AuditAsync(Guid ownerId, string action, IdentityDocument document, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } id ? id[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        return auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), ownerId, action, nameof(IdentityDocument), document.Id.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(), correlationId, Now), cancellationToken);
    }

    /// <summary>In-app and push per the recipient's preferences (FE-19). A delivery failure is logged, never thrown.</summary>
    public async Task NotifyAsync(Guid userId, string title, string content, Guid documentId, CancellationToken cancellationToken)
    {
        try
        {
            await notifications.NotifyAsync(userId, NotificationType.System, title, content, ReferenceType, documentId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotifyFailed(logger, exception, documentId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification for identity document {DocumentId} could not be delivered.")]
    private static partial void LogNotifyFailed(ILogger logger, Exception exception, Guid documentId);
}
