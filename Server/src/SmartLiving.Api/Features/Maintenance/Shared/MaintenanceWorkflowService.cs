using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Sensitive maintenance actions written to the audit log (BR-44).</summary>
public static class MaintenanceAuditAction
{
    public const string RequestCancelled = "MAINTENANCE_REQUEST_CANCELLED";
    public const string AssignmentCancelled = "MAINTENANCE_ASSIGNMENT_CANCELLED";
}

/// <summary>Notification about a request, sent by <see cref="MaintenanceWorkflowService.DeliverAsync"/>; skipped when <see cref="UserId"/> is null (no login).</summary>
public sealed record MaintenanceNotice(Guid? UserId, string Title, string Content);

/// <summary>
/// Request scope, timeline (BR-36), notifications, images, audit log and saving with the RowVersion check, shared by
/// the maintenance use cases.
/// </summary>
public sealed partial class MaintenanceWorkflowService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    INotificationService notificationService,
    IMaintenanceAttachmentRepository attachmentRepository,
    IAuditLogRepository auditLogRepository,
    IFileStorage fileStorage,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor,
    ILogger<MaintenanceWorkflowService> logger,
    TimeProvider clock)
{
    private const int MaxCorrelationIdLength = 64;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------------------------------------------------------------- data scope (BR-05)
    public async Task<MaintenanceRequestScope> GetScopeAsync(Guid requestId, CancellationToken cancellationToken) =>
        await requestRepository.GetScopeAsync(requestId, cancellationToken)
        ?? throw BusinessException.NotFound("maintenance request");

    /// <summary>Tracked request; callers have already checked the scope.</summary>
    public async Task<MaintenanceRequest> GetRequestAsync(Guid requestId, CancellationToken cancellationToken) =>
        await requestRepository.GetByIdAsync(requestId, cancellationToken)
        ?? throw BusinessException.NotFound("maintenance request");

    // ---------------------------------------------------------------- timeline and notifications
    public async Task<MaintenanceEvent> AddEventAsync(MaintenanceRequest request, Guid? assignmentId, string action,
        string? fromStatus, string? note, Guid actorUserId, CancellationToken cancellationToken)
    {
        var entry = new MaintenanceEvent(Guid.NewGuid(), request.Id, assignmentId, action, fromStatus, request.Status,
            note, actorUserId, Now);
        await eventRepository.AddAsync(entry, cancellationToken);
        return entry;
    }

    /// <summary>
    /// Sends the notices through FE-19 (<see cref="INotificationService"/>: the recipient's preferences, in-app and push)
    /// <b>after</b> the business change has been committed. A delivery failure is logged and never undoes or fails the
    /// action (CR12).
    /// </summary>
    public async Task DeliverAsync(Guid requestId, IEnumerable<MaintenanceNotice> notices, CancellationToken cancellationToken)
    {
        foreach (var notice in notices)
        {
            if (notice.UserId is not { } userId)
            {
                continue;
            }
            try
            {
                await notificationService.NotifyAsync(userId, NotificationType.Maintenance, notice.Title, notice.Content,
                    nameof(MaintenanceRequest), requestId, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogNotificationFailed(logger, exception, requestId, userId);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Notification about maintenance request {RequestId} to user {UserId} failed; the change itself was committed.")]
    private static partial void LogNotificationFailed(ILogger logger, Exception exception, Guid requestId, Guid userId);

    /// <summary>In-app notification (FE-19) saved with the use case's own changes; skipped when the recipient has no login.</summary>
    public async Task NotifyAsync(Guid? userId, string title, string content, Guid requestId, CancellationToken cancellationToken)
    {
        if (userId is { } id)
        {
            await notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), id, NotificationType.Maintenance,
                title, content, nameof(MaintenanceRequest), requestId, Now), cancellationToken);
        }
    }

    // ---------------------------------------------------------------- images
    public async Task StoreImagesAsync(IReadOnlyList<UploadedFile> images, Guid requestId, string stage, Guid uploadedBy,
        Guid? eventId, CancellationToken cancellationToken)
    {
        foreach (var image in images)
        {
            var path = await fileStorage.StorePrivateAsync(image.Content, image.FileName, image.ContentType, cancellationToken);
            await attachmentRepository.AddAsync(new MaintenanceAttachment(Guid.NewGuid(), requestId, stage, path,
                image.ContentType.ToLowerInvariant(), uploadedBy, Now, eventId), cancellationToken);
        }
    }

    /// <summary>
    /// Report photos (stage Report) of the request; NOT_FOUND when one of <paramref name="attachmentIds"/> is not one of
    /// them, so technician photos and photos of other requests can never be removed through it.
    /// </summary>
    public async Task<IReadOnlyList<MaintenanceAttachment>> GetReportImagesAsync(Guid requestId,
        IReadOnlyCollection<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        var images = await attachmentRepository.FindAsync(a => a.RequestId == requestId && a.Stage == AttachmentStage.Report,
            cancellationToken);
        return attachmentIds.Any(id => images.All(a => a.Id != id)) ? throw BusinessException.NotFound("image") : images;
    }

    /// <summary>Removes the database rows; the stored files are kept so the audit trail can still be investigated.</summary>
    public void RemoveImages(IEnumerable<MaintenanceAttachment> images)
    {
        foreach (var image in images)
        {
            attachmentRepository.Remove(image);
        }
    }

    // ---------------------------------------------------------------- audit log (BR-44)
    /// <summary>Adds an audit entry saved with the use case's own unit of work, so it commits together with the change.</summary>
    public Task AuditAsync(string action, MaintenanceRequest request, Guid actorUserId, string? detail,
        CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } id ? id[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        return auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actorUserId, action, nameof(MaintenanceRequest),
            request.Id.ToString(), detail, http?.Connection.RemoteIpAddress?.ToString(), correlationId, Now), cancellationToken);
    }

    // ---------------------------------------------------------------- saving
    /// <summary>Commits; a concurrent change of the same request (RowVersion) becomes 409 CONCURRENCY_CONFLICT.</summary>
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw ConcurrencyConflict();
        }
    }

    /// <summary>Runs several saves in one transaction (needed when an assignment is closed and replaced).</summary>
    public async Task InTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(work, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw ConcurrencyConflict();
        }
    }

    public Task SaveInsideTransactionAsync(CancellationToken cancellationToken) => unitOfWork.SaveChangesAsync(cancellationToken);

    private static BusinessException ConcurrencyConflict() =>
        new(ErrorKind.Conflict, "CONCURRENCY_CONFLICT", "The request was changed by someone else. Please reload and try again.");
}
