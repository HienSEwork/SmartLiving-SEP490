using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>The signed-in technician's tasks (BR-34) and the task details, shared by the FE-12 use cases.</summary>
public sealed class TaskAccessService(
    ITechnicianRepository technicianRepository,
    IMaintenanceTaskRepository taskRepository,
    IMaintenanceEventRepository eventRepository,
    IMaintenanceAttachmentRepository attachmentRepository,
    IAiDiagnosisRepository aiDiagnosisRepository,
    IMaintenanceQuoteRepository quoteRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    MaintenanceWorkflowService workflow,
    IMapper mapper)
{
    /// <summary>Ids of the signed-in technician's roster entries: one per owner they work for, empty when they are in no roster.</summary>
    public async Task<IReadOnlyList<Guid>> GetMyTechnicianIdsAsync(Actor actor, CancellationToken cancellationToken) =>
        (await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken)).Select(t => t.Id).ToList();

    /// <summary>BR-34: a technician works only on tasks assigned to them, whichever owner assigned them.</summary>
    public async Task<MaintenanceTaskRow> GetMyTaskAsync(Actor actor, Guid taskId, CancellationToken cancellationToken)
    {
        var mine = await GetMyTechnicianIdsAsync(actor, cancellationToken);
        var row = await taskRepository.GetRowAsync(taskId, cancellationToken) ?? throw BusinessException.NotFound("task");
        return mine.Contains(row.TechnicianId)
            ? row
            : throw new BusinessException(ErrorKind.Forbidden, "TASK_NOT_ASSIGNED_TO_YOU", "This task is assigned to another technician.");
    }

    /// <summary>Tracked task and request; the assignment must still be active.</summary>
    public async Task<(MaintenanceTask Task, MaintenanceRequest Request)> LoadOpenTaskAsync(MaintenanceTaskRow row,
        CancellationToken cancellationToken)
    {
        if (row.AssignmentStatus != AssignmentStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "TASK_CLOSED",
                $"This task is no longer open (assignment {row.AssignmentStatus}).");
        }
        var task = await taskRepository.GetByIdAsync(row.Id, cancellationToken) ?? throw BusinessException.NotFound("task");
        return (task, await workflow.GetRequestAsync(row.RequestId, cancellationToken));
    }

    public static void EnsureAccepted(MaintenanceTask task, string action)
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

    public static BusinessException InvalidTaskStatus(string action, string progress) =>
        new(ErrorKind.Conflict, "INVALID_STATUS", $"The task cannot be {action} while it is {progress}.");

    public async Task<MaintenanceTaskDetailResponse> ReloadAsync(Guid taskId, CancellationToken cancellationToken) =>
        await BuildDetailAsync(await taskRepository.GetRowAsync(taskId, cancellationToken)
                               ?? throw BusinessException.NotFound("task"), cancellationToken);

    public async Task<MaintenanceTaskDetailResponse> BuildDetailAsync(MaintenanceTaskRow row, CancellationToken cancellationToken)
    {
        var allEvents = await eventRepository.ListForRequestAsync(row.RequestId, cancellationToken);
        var events = allEvents.Where(e => e.AssignmentId == row.AssignmentId).ToList();
        var eventIds = events.Select(e => e.Id).ToHashSet();
        var allAttachments = mapper.Map<List<MaintenanceAttachmentResponse>>(
            (await attachmentRepository.FindAsync(a => a.RequestId == row.RequestId, cancellationToken)).OrderBy(a => a.UploadedAt));
        var attachments = allAttachments.Where(a => a.EventId is null || eventIds.Contains(a.EventId.Value)).ToList();
        var previous = (await assignmentRepository.ListForRequestAsync(row.RequestId, cancellationToken))
            .TakeWhile(a => a.Id != row.AssignmentId)
            .Where(a => a.TaskProgress == TaskProgress.Failed)
            .Select(a =>
            {
                var ids = allEvents.Where(e => e.AssignmentId == a.Id).Select(e => e.Id).ToHashSet();
                return new PreviousRepairResponse(a.TechnicianName, a.Specialty, a.CompletedAt, a.FailureCode, a.FailureReason, a.Result,
                    allAttachments.Where(p => p.EventId is { } eventId && ids.Contains(eventId)).ToList());
            })
            .ToList();
        var diagnosis = (await aiDiagnosisRepository.FindAsync(d => d.RequestId == row.RequestId, cancellationToken))
            .OrderByDescending(d => d.CreatedAt).FirstOrDefault();
        var byEvent = attachments.Where(a => a.EventId is not null).ToLookup(a => a.EventId!.Value);
        var quoteRows = (await quoteRepository.ListForRequestAsync(row.RequestId, cancellationToken))
            .Where(q => q.AssignmentId == row.AssignmentId).ToList();
        var quotes = mapper.Map<List<MaintenanceQuoteResponse>>(quoteRows);
        var price = QuoteService.LatestApproved(quoteRows, row.AssignmentId);

        return new MaintenanceTaskDetailResponse(
            row.Id, row.AssignmentId, row.AssignmentStatus, row.Progress, row.RequestId, row.RequestNo, row.Category,
            row.Title, row.Description, row.Priority, row.RequestStatus, row.PreferredTime,
            mapper.Map<MaintenanceTaskLocationResponse>(row), row.ResidentName, row.ResidentPhone, row.AssignedAt,
            row.ScheduledAt, row.AssignmentNote, row.Note, row.Result, row.FailureReason, row.MaterialCost, row.LaborCost,
            row.StartedAt, row.CompletedAt,
            attachments.Where(a => a.EventId is null).ToList(),
            diagnosis is null ? null : mapper.Map<AiDiagnosisSummaryResponse>(diagnosis),
            events.Select(e => new MaintenanceEventResponse(e.Id, e.AssignmentId, e.Action, e.FromStatus, e.ToStatus, e.Note,
                e.ActorUserId, e.ActorName, e.ActorRole, e.CreatedAt, byEvent[e.Id].ToList())).ToList(),
            row.QuoteRequired, row.CostLimit, quotes, previous, row.DurationMinutes,
            MaintenanceVisit.PurposeOf(row.QuoteRequired, row.Progress, row.ScheduledAt, price),
            MaintenanceVisit.NeedsRepairDate(row.Progress, row.ScheduledAt, price), row.OwnerName, row.OwnerPhone);
    }
}
