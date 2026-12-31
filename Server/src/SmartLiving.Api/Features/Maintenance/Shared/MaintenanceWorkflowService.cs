using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Infrastructure.Zalo;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Sensitive maintenance actions written to the audit log (BR-44).</summary>
public static class MaintenanceAuditAction
{
    public const string RequestCancelled = "MAINTENANCE_REQUEST_CANCELLED";
    public const string RequestRejected = "MAINTENANCE_REQUEST_REJECTED";
    public const string AssignmentCancelled = "MAINTENANCE_ASSIGNMENT_CANCELLED";
    public const string QuoteApproved = "MAINTENANCE_QUOTE_APPROVED";
    public const string QuoteRejected = "MAINTENANCE_QUOTE_REJECTED";
    public const string ShareCollected = "MAINTENANCE_RESIDENT_SHARE_COLLECTED";
    public const string ShareWaived = "MAINTENANCE_RESIDENT_SHARE_WAIVED";
    /// <summary>BR-38: the owner went ahead, or closed the record, without the resident's agreement.</summary>
    public const string CostOwnerDecided = "MAINTENANCE_COST_OWNER_DECIDED";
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
    INotificationService notificationService,
    IMaintenanceAttachmentRepository attachmentRepository,
    IAuditLogRepository auditLogRepository,
    IFileStorage fileStorage,
    IUnitOfWork unitOfWork,
    IZaloAlertSender zalo,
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
    /// <summary>Adds a timeline entry and touches the request, so every recorded action takes part in the RowVersion check.</summary>
    public async Task<MaintenanceEvent> AddEventAsync(MaintenanceRequest request, Guid? assignmentId, string action,
        string? fromStatus, string? note, Guid actorUserId, CancellationToken cancellationToken)
    {
        var entry = new MaintenanceEvent(Guid.NewGuid(), request.Id, assignmentId, action, fromStatus, request.Status,
            note, actorUserId, Now);
        await eventRepository.AddAsync(entry, cancellationToken);
        request.Touch(entry.CreatedAt);
        return entry;
    }

    /// <summary>
    /// Who agreed to the cost last, or null when nobody did. An agreement binds only that person: the room may have another
    /// contract holder since. <paramref name="assignmentId"/> limits it to the quote of that assignment.
    /// </summary>
    public async Task<Guid?> CostAgreedByAsync(Guid requestId, Guid? assignmentId, CancellationToken cancellationToken) =>
        CostAgreedBy(await eventRepository.ListForRequestAsync(requestId, cancellationToken), assignmentId);

    public static Guid? CostAgreedBy(IEnumerable<MaintenanceEventRow> events, Guid? assignmentId) =>
        events.LastOrDefault(e => e.Action == MaintenanceEventAction.ResidentAgreed && (assignmentId is null || e.AssignmentId == assignmentId))
            ?.ActorUserId;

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

    /// <summary>
    /// Urgent maintenance on the Zalo bot, when <see cref="MaintenanceRequest.TakeUrgentAlert"/> says an alert is due: a request
    /// arrives as High or Urgent, or reaches one of them for the first time.
    /// No resident name or phone leaves the system. Called after the commit; sending never fails the action (CR12).
    /// </summary>
    public Task AlertUrgentAsync(MaintenanceRequest request, string houseName, string roomCode, CancellationToken cancellationToken)
    {
        var level = request.Priority == MaintenancePriority.Urgent ? "KHẨN CẤP" : "CAO";
        string[] lines =
        [
            $"SmartLiving - Yêu cầu sửa chữa mức {level}",
            $"Mã: {request.RequestNo}",
            $"Nhà trọ: {houseName} - Phòng {roomCode}",
            $"Nội dung: {request.Title}",
            "Vui lòng mở SmartLiving để phân công.",
        ];
        return zalo.SendAsync(string.Join('\n', lines), cancellationToken);
    }

    // ---------------------------------------------------------------- images
    public async Task StoreImagesAsync(IReadOnlyList<UploadedFile> images, Guid requestId, string stage, Guid uploadedBy,
        Guid? eventId, CancellationToken cancellationToken)
    {
        foreach (var image in images)
        {
            // Stored with the type found in the content and a matching extension, never with what the client claimed.
            var type = image.DetectedType
                       ?? throw new InvalidOperationException("Images must be validated with MaintenanceRules.ValidateImages before they are stored.");
            var path = await fileStorage.StorePrivateAsync(image.Content, "image" + ImageSignature.Extension(type), type, cancellationToken);
            await attachmentRepository.AddAsync(new MaintenanceAttachment(Guid.NewGuid(), requestId, stage, path, type,
                uploadedBy, Now, eventId), cancellationToken);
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
    /// <summary>
    /// Commits; a concurrent change of the same request (RowVersion), quote or cost, or a second record where only one is
    /// allowed (unique index), becomes 409 CONCURRENCY_CONFLICT.
    /// </summary>
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsConflict(exception))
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
        catch (DbUpdateException exception) when (IsConflict(exception))
        {
            throw ConcurrencyConflict();
        }
    }

    public Task SaveInsideTransactionAsync(CancellationToken cancellationToken) => unitOfWork.SaveChangesAsync(cancellationToken);

    private static bool IsConflict(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException || exception.InnerException is SqlException { Number: 2601 or 2627 };

    private static BusinessException ConcurrencyConflict() =>
        new(ErrorKind.Conflict, "CONCURRENCY_CONFLICT", "The request was changed by someone else. Please reload and try again.");
}
