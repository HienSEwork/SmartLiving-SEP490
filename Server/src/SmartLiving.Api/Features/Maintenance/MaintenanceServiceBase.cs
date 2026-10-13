using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Rules shared by the maintenance services (FE-10 … FE-13): data scope (BR-05), the request timeline (BR-36),
/// notifications, image validation and Report 3 error messages.
/// </summary>
public abstract class MaintenanceServiceBase(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    // Messages from Report 3 §5.3.
    protected static string Msg02(string label) => $"The {label} field is required.";
    protected const string Msg03 = "Invalid input. Please check again.";
    protected const string Msg04 = "This record already exists.";

    public const int MaxImages = 5;
    public const long MaxImageBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> ImageTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    protected IMaintenanceRequestRepository Requests => requestRepository;

    protected IMaintenanceEventRepository Events => eventRepository;

    protected DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------------------------------------------------------------- data scope (BR-05)
    protected async Task<MaintenanceRequestScope> GetScopeAsync(Guid requestId, CancellationToken cancellationToken) =>
        await requestRepository.GetScopeAsync(requestId, cancellationToken)
        ?? throw BusinessException.NotFound("maintenance request");

    protected static bool IsOwnerOf(MaintenanceRequestScope scope, Actor actor) =>
        actor.Role == AppRoles.Owner && scope.OwnerId == actor.UserId;

    protected static bool IsResidentOf(MaintenanceRequestScope scope, Actor actor) =>
        actor.Role == AppRoles.Resident && scope.ResidentUserId == actor.UserId;

    /// <summary>Tracked request; callers have already checked the scope.</summary>
    protected async Task<MaintenanceRequest> GetRequestAsync(Guid requestId, CancellationToken cancellationToken) =>
        await requestRepository.GetByIdAsync(requestId, cancellationToken)
        ?? throw BusinessException.NotFound("maintenance request");

    // ---------------------------------------------------------------- timeline and notifications
    protected async Task<MaintenanceEvent> AddEventAsync(MaintenanceRequest request, Guid? assignmentId, string action,
        string? fromStatus, string? note, Guid actorUserId, CancellationToken cancellationToken)
    {
        var entry = new MaintenanceEvent(Guid.NewGuid(), request.Id, assignmentId, action, fromStatus, request.Status,
            note, actorUserId, Now);
        await eventRepository.AddAsync(entry, cancellationToken);
        return entry;
    }

    /// <summary>In-app notification (FE-19); skipped when the recipient has no login.</summary>
    protected async Task NotifyAsync(Guid? userId, string title, string content, Guid requestId, CancellationToken cancellationToken)
    {
        if (userId is { } id)
        {
            await notificationRepository.AddAsync(new AppNotification(Guid.NewGuid(), id, NotificationType.Maintenance,
                title, content, nameof(MaintenanceRequest), requestId, Now), cancellationToken);
        }
    }

    /// <summary>Commits; a concurrent change of the same request (RowVersion) becomes 409 CONCURRENCY_CONFLICT.</summary>
    protected async Task SaveAsync(CancellationToken cancellationToken)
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
    protected async Task InTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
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

    protected Task SaveInsideTransactionAsync(CancellationToken cancellationToken) => unitOfWork.SaveChangesAsync(cancellationToken);

    // ---------------------------------------------------------------- images
    protected static void ValidateImages(IReadOnlyList<UploadedFile> images, string field)
    {
        if (images.Count > MaxImages)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"At most {MaxImages} images can be attached.", field);
        }
        foreach (var image in images)
        {
            if (image.Length is <= 0 or > MaxImageBytes
                || !ImageTypes.Contains(image.ContentType)
                || !ImageExtensions.Contains(Path.GetExtension(image.FileName)))
            {
                throw new BusinessException(ErrorKind.Validation, "MSG03",
                    $"Images must be JPEG, PNG or WebP files of at most {MaxImageBytes / 1024 / 1024} MB.", field);
            }
        }
    }

    protected async Task StoreImagesAsync(IFileStorage storage, IMaintenanceAttachmentRepository attachments,
        IReadOnlyList<UploadedFile> images, Guid requestId, string stage, Guid uploadedBy, Guid? eventId,
        CancellationToken cancellationToken)
    {
        foreach (var image in images)
        {
            var path = await storage.StorePrivateAsync(image.Content, image.FileName, image.ContentType, cancellationToken);
            await attachments.AddAsync(new MaintenanceAttachment(Guid.NewGuid(), requestId, stage, path,
                image.ContentType.ToLowerInvariant(), uploadedBy, Now, eventId), cancellationToken);
        }
    }

    // ---------------------------------------------------------------- input validation
    protected static string Required(string? value, string field, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02(label), field);
        }
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? throw Invalid(field) : trimmed;
    }

    protected static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? throw Invalid(field) : trimmed;
    }

    /// <summary>Case-insensitive match against <paramref name="allowed"/>, returning the canonical spelling.</summary>
    protected static string? OneOf(string? value, IReadOnlyList<string> allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase))
               ?? throw Invalid(field);
    }

    protected static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);

    protected static BusinessException InvalidStatus(string action, string status) =>
        new(ErrorKind.Conflict, "INVALID_STATUS", $"The request cannot be {action} while it is {status}.");

    private static BusinessException ConcurrencyConflict() =>
        new(ErrorKind.Conflict, "CONCURRENCY_CONFLICT", "The request was changed by someone else. Please reload and try again.");
}
