using AutoMapper;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Integrations.Storage;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

/// <summary>FE-12 Maintenance Task Management (UC-55 … UC-59).</summary>
public sealed class MaintenanceTaskService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceTaskRepository taskRepository,
    IMaintenanceAttachmentRepository attachmentRepository,
    IAiDiagnosisRepository aiDiagnosisRepository,
    ITechnicianRepository technicianRepository,
    IFileStorage fileStorage,
    IMapper mapper)
    : MaintenanceServiceBase(requestRepository, eventRepository, notificationRepository, unitOfWork, clock), IMaintenanceTaskService
{
    /// <summary>How long a finished task stays in "my tasks".</summary>
    public static readonly TimeSpan RecentlyFinished = TimeSpan.FromDays(30);

    private const string Success = "Success";
    private const string Failed = "Failed";

    // ---------------------------------------------------------------- UC-55 View Assigned Tasks
    public async Task<IReadOnlyList<MaintenanceTaskSummaryResponse>> ListMineAsync(MaintenanceActor actor,
        MaintenanceTaskQuery query, CancellationToken cancellationToken)
    {
        var progress = OneOf(query.Status, TaskProgress.All, "status");
        var priority = OneOf(query.Priority, MaintenancePriority.All, "priority");
        var technician = await GetMyProfileAsync(actor, cancellationToken);

        var rows = await taskRepository.ListForTechnicianAsync(technician.Id, Now - RecentlyFinished, cancellationToken);
        var filtered = rows
            .Where(r => (progress is null || r.Progress == progress) && (priority is null || r.Priority == priority))
            .OrderBy(r => TaskProgress.IsFinished(r.Progress))                 // open tasks first
            .ThenBy(r => MaintenancePriority.Rank(r.Priority))
            .ThenBy(r => r.ScheduledAt ?? r.AssignedAt);
        return mapper.Map<List<MaintenanceTaskSummaryResponse>>(filtered);
    }

    // ---------------------------------------------------------------- UC-56 View Task Details
    public async Task<MaintenanceTaskDetailResponse> GetAsync(MaintenanceActor actor, Guid taskId, CancellationToken cancellationToken)
    {
        var row = await GetMyTaskAsync(actor, taskId, cancellationToken);
        return await BuildDetailAsync(row, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-57 Accept Maintenance Task
    public async Task<MaintenanceTaskDetailResponse> AcceptAsync(MaintenanceActor actor, Guid taskId, CancellationToken cancellationToken)
    {
        var row = await GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, request) = await LoadOpenTaskAsync(row, cancellationToken);
        if (task.Progress != TaskProgress.Assigned)
        {
            throw InvalidTaskStatus("accepted", task.Progress);
        }
        var scope = await GetScopeAsync(request.Id, cancellationToken);

        var now = Now;
        var from = request.Status;
        task.Accept(now);
        request.ChangeStatus(MaintenanceRequestStatus.Accepted, now);
        await AddEventAsync(request, row.AssignmentId, MaintenanceEventAction.Accepted, from, null, actor.UserId, cancellationToken);
        var message = $"{request.RequestNo} - {request.Title}, phòng {scope.RoomCode}: kỹ thuật viên đã nhận việc.";
        await NotifyAsync(scope.OwnerId, "Kỹ thuật viên đã nhận việc", message, request.Id, cancellationToken);
        await NotifyAsync(scope.ResidentUserId, "Kỹ thuật viên đã nhận việc", message, request.Id, cancellationToken);
        await SaveAsync(cancellationToken);

        return await ReloadAsync(taskId, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-58 Update Task Progress
    public async Task<MaintenanceTaskDetailResponse> RecordProgressAsync(MaintenanceActor actor, Guid taskId,
        TaskProgressRequest request, IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var note = Required(request.Note, "note", "note", 1000);
        ValidateImages(images, "images");
        var row = await GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await LoadOpenTaskAsync(row, cancellationToken);
        EnsureAccepted(task, "updated");

        var from = entity.Status;
        task.RecordProgress(note, Now);
        if (entity.Status == MaintenanceRequestStatus.Accepted)
        {
            entity.ChangeStatus(MaintenanceRequestStatus.InProgress, Now);
        }
        var entry = await AddEventAsync(entity, row.AssignmentId, MaintenanceEventAction.Progress, from, note, actor.UserId,
            cancellationToken);
        await StoreImagesAsync(fileStorage, attachmentRepository, images, entity.Id, AttachmentStage.Before, actor.UserId,
            entry.Id, cancellationToken);
        await SaveAsync(cancellationToken);

        return await ReloadAsync(taskId, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-59 Complete Maintenance Task
    public async Task<MaintenanceTaskDetailResponse> CompleteAsync(MaintenanceActor actor, Guid taskId,
        CompleteTaskRequest request, IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken)
    {
        var outcome = OneOf(request.Outcome, [Success, Failed], "outcome")
                      ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("outcome"), "outcome");
        var result = Required(request.Result, "result", "result", 500);
        var succeeded = outcome == Success;
        var failureReason = succeeded
            ? null
            : Required(request.FailureReason, "failureReason", "failure reason", 500);
        var materialCost = ValidCost(request.MaterialCost, "materialCost");
        var laborCost = ValidCost(request.LaborCost, "laborCost");
        ValidateImages(images, "images");

        var row = await GetMyTaskAsync(actor, taskId, cancellationToken);
        var (task, entity) = await LoadOpenTaskAsync(row, cancellationToken);
        EnsureAccepted(task, "completed");
        var assignment = await assignmentRepository.GetByIdAsync(row.AssignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        var scope = await GetScopeAsync(entity.Id, cancellationToken);

        var now = Now;
        var from = entity.Status;
        task.Finish(succeeded, result, failureReason, materialCost, laborCost, now);
        assignment.Close(AssignmentStatus.Completed, now);
        entity.Complete(now);
        var entry = await AddEventAsync(entity, assignment.Id,
            succeeded ? MaintenanceEventAction.Completed : MaintenanceEventAction.Failed, from,
            succeeded ? result : $"{result}. Lý do: {failureReason}", actor.UserId, cancellationToken);
        await StoreImagesAsync(fileStorage, attachmentRepository, images, entity.Id, AttachmentStage.After, actor.UserId,
            entry.Id, cancellationToken);

        var title = succeeded ? "Yêu cầu sửa chữa đã hoàn thành" : "Sửa chữa không thành công";
        var message = $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}: {(succeeded ? result : failureReason)}";
        await NotifyAsync(scope.OwnerId, title, message, entity.Id, cancellationToken);
        await NotifyAsync(scope.ResidentUserId, title, message, entity.Id, cancellationToken);
        await SaveAsync(cancellationToken);

        return await ReloadAsync(taskId, cancellationToken);
    }

    // ---------------------------------------------------------------- helpers
    private async Task<Technician> GetMyProfileAsync(MaintenanceActor actor, CancellationToken cancellationToken) =>
        await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken)
        ?? throw BusinessException.NotFound("technician profile");

    /// <summary>BR-34: a technician works only on tasks assigned to them.</summary>
    private async Task<MaintenanceTaskRow> GetMyTaskAsync(MaintenanceActor actor, Guid taskId, CancellationToken cancellationToken)
    {
        var technician = await GetMyProfileAsync(actor, cancellationToken);
        var row = await taskRepository.GetRowAsync(taskId, cancellationToken) ?? throw BusinessException.NotFound("task");
        return row.TechnicianId == technician.Id
            ? row
            : throw new BusinessException(ErrorKind.Forbidden, "TASK_NOT_ASSIGNED_TO_YOU", "This task is assigned to another technician.");
    }

    /// <summary>Tracked task and request; the assignment must still be active.</summary>
    private async Task<(MaintenanceTask Task, MaintenanceRequest Request)> LoadOpenTaskAsync(MaintenanceTaskRow row,
        CancellationToken cancellationToken)
    {
        if (row.AssignmentStatus != AssignmentStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "TASK_CLOSED",
                $"This task is no longer open (assignment {row.AssignmentStatus}).");
        }
        var task = await taskRepository.GetByIdAsync(row.Id, cancellationToken) ?? throw BusinessException.NotFound("task");
        return (task, await GetRequestAsync(row.RequestId, cancellationToken));
    }

    private static void EnsureAccepted(MaintenanceTask task, string action)
    {
        if (task.Progress == TaskProgress.Assigned)
        {
            throw new BusinessException(ErrorKind.Conflict, "TASK_NOT_ACCEPTED", "Accept the task before it can be " + action + ".");
        }
        if (task.Progress is not (TaskProgress.Accepted or TaskProgress.InProgress))
        {
            throw InvalidTaskStatus(action, task.Progress);
        }
    }

    private static decimal? ValidCost(decimal? value, string field) =>
        value is < 0 or > 1_000_000_000_000m ? throw Invalid(field) : value;

    private async Task<MaintenanceTaskDetailResponse> ReloadAsync(Guid taskId, CancellationToken cancellationToken) =>
        await BuildDetailAsync(await taskRepository.GetRowAsync(taskId, cancellationToken)
                               ?? throw BusinessException.NotFound("task"), cancellationToken);

    private async Task<MaintenanceTaskDetailResponse> BuildDetailAsync(MaintenanceTaskRow row, CancellationToken cancellationToken)
    {
        var events = (await Events.ListForRequestAsync(row.RequestId, cancellationToken))
            .Where(e => e.AssignmentId == row.AssignmentId)
            .ToList();
        var eventIds = events.Select(e => e.Id).ToHashSet();
        var attachments = mapper.Map<List<MaintenanceAttachmentResponse>>(
            (await attachmentRepository.FindAsync(a => a.RequestId == row.RequestId, cancellationToken))
            .Where(a => a.EventId is null || eventIds.Contains(a.EventId.Value))
            .OrderBy(a => a.UploadedAt));
        var diagnosis = (await aiDiagnosisRepository.FindAsync(d => d.RequestId == row.RequestId, cancellationToken))
            .OrderByDescending(d => d.CreatedAt).FirstOrDefault();
        var byEvent = attachments.Where(a => a.EventId is not null).ToLookup(a => a.EventId!.Value);

        return new MaintenanceTaskDetailResponse(
            row.Id, row.AssignmentId, row.AssignmentStatus, row.Progress, row.RequestId, row.RequestNo, row.Category,
            row.Title, row.Description, row.Priority, row.RequestStatus, row.PreferredTime,
            mapper.Map<MaintenanceTaskLocationResponse>(row), row.ResidentName, row.ResidentPhone, row.AssignedAt,
            row.ScheduledAt, row.AssignmentNote, row.Note, row.Result, row.FailureReason, row.MaterialCost, row.LaborCost,
            row.StartedAt, row.CompletedAt,
            attachments.Where(a => a.EventId is null).ToList(),
            diagnosis is null ? null : mapper.Map<AiDiagnosisSummaryResponse>(diagnosis),
            events.Select(e => new MaintenanceEventResponse(e.Id, e.AssignmentId, e.Action, e.FromStatus, e.ToStatus, e.Note,
                e.ActorUserId, e.ActorName, e.ActorRole, e.CreatedAt, byEvent[e.Id].ToList())).ToList());
    }

    private static BusinessException InvalidTaskStatus(string action, string progress) =>
        new(ErrorKind.Conflict, "INVALID_STATUS", $"The task cannot be {action} while it is {progress}.");
}
