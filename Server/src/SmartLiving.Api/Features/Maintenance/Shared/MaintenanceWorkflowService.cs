using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Request scope, timeline (BR-36), notifications, images and saving with the RowVersion check, shared by the
/// maintenance use cases.
/// </summary>
public sealed class MaintenanceWorkflowService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IMaintenanceAttachmentRepository attachmentRepository,
    IFileStorage fileStorage,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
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

    /// <summary>In-app notification (FE-19); skipped when the recipient has no login.</summary>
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
