using AutoMapper;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

/// <summary>FE-11 Maintenance Assignment Management (UC-50, UC-52 … UC-54).</summary>
public sealed class MaintenanceAssignmentService(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    IMaintenanceService maintenanceService,
    IMapper mapper)
    : MaintenanceServiceBase(requestRepository, eventRepository, notificationRepository, unitOfWork, clock), IMaintenanceAssignmentService
{
    // ---------------------------------------------------------------- UC-50 View Pending Maintenance Requests
    public async Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> GetBoardAsync(MaintenanceActor actor,
        MaintenanceBoardQuery query, CancellationToken cancellationToken)
    {
        var sortBy = OneOf(query.SortBy, ["priority", "createdAt"], "sortBy") ?? "priority";
        var descending = (OneOf(query.SortDirection, ["asc", "desc"], "sortDirection") ?? "asc") == "desc";
        var filter = new MaintenanceRequestFilter
        {
            OwnerId = actor.Role == AppRoles.Admin ? null : actor.UserId,
            MiniHouseId = query.MiniHouseId,
            Statuses = [MaintenanceRequestStatus.Pending],
            Priority = OneOf(query.Priority, MaintenancePriority.All, "priority"),
        };
        var rows = await Requests.SearchAsync(filter, cancellationToken);

        // "priority asc" means the most urgent first; equal priorities keep first-come, first-served order.
        IEnumerable<MaintenanceRequestRow> sorted = sortBy == "priority"
            ? descending
                ? rows.OrderByDescending(r => MaintenancePriority.Rank(r.Priority)).ThenBy(r => r.CreatedAt)
                : rows.OrderBy(r => MaintenancePriority.Rank(r.Priority)).ThenBy(r => r.CreatedAt)
            : descending ? rows.OrderByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.CreatedAt);
        return mapper.Map<List<MaintenanceRequestSummaryResponse>>(sorted);
    }

    // ---------------------------------------------------------------- UC-52 Assign Technician
    public async Task<MaintenanceRequestDetailResponse> AssignAsync(MaintenanceActor actor, Guid requestId,
        AssignTechnicianRequest request, CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(requestId, cancellationToken);
        if (!IsOwnerOf(scope, actor))
        {
            throw BusinessException.NotFound("maintenance request");
        }
        var (scheduledAt, note) = ValidateAssignment(request.TechnicianId, request.ScheduledAt, request.Note);

        var entity = await GetRequestAsync(requestId, cancellationToken);
        if (entity.Status != MaintenanceRequestStatus.Pending
            || await assignmentRepository.GetActiveForRequestAsync(requestId, cancellationToken) is not null)
        {
            throw InvalidStatus("assigned", entity.Status);
        }
        var technician = await GetAssignableTechnicianAsync(request.TechnicianId!.Value, scope.OwnerId, cancellationToken);

        var from = entity.Status;
        var assignment = await CreateAssignmentAsync(entity, technician, actor.UserId, scheduledAt, note, cancellationToken);
        await AddEventAsync(entity, assignment.Id, MaintenanceEventAction.Assigned, from,
            WithNote($"Giao cho {technician.FullName}", note), actor.UserId, cancellationToken);
        await NotifyAsync(technician.UserId, "Bạn được giao việc",
            $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}.", entity.Id, cancellationToken);
        await NotifyAsync(scope.ResidentUserId, "Yêu cầu sửa chữa đã được phân công",
            $"{entity.RequestNo} đã được giao cho kỹ thuật viên {technician.FullName}.", entity.Id, cancellationToken);
        await SaveAsync(cancellationToken);

        return await maintenanceService.GetDetailAsync(actor, requestId, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-53 Reassign Technician
    public async Task<MaintenanceRequestDetailResponse> ReassignAsync(MaintenanceActor actor, Guid assignmentId,
        ReassignTechnicianRequest request, CancellationToken cancellationToken)
    {
        var (current, scope) = await GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        EnsureStillOpen(current, "reassigned");
        var (scheduledAt, note) = ValidateAssignment(request.TechnicianId, request.ScheduledAt, request.Note);
        var reason = Optional(request.Reason, "reason", 300);
        if (request.TechnicianId == current.TechnicianId)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Choose a different technician.", "technicianId");
        }

        var entity = await GetRequestAsync(current.RequestId, cancellationToken);
        var currentTask = await taskRepository.GetByAssignmentAsync(current.Id, cancellationToken);
        var previous = await technicianRepository.GetByIdAsync(current.TechnicianId, cancellationToken);
        var technician = await GetAssignableTechnicianAsync(request.TechnicianId!.Value, scope.OwnerId, cancellationToken);

        var from = entity.Status;
        await InTransactionAsync(async ct =>
        {
            // The unique "one active assignment per request" index requires closing the old one first.
            var now = Now;
            current.Close(AssignmentStatus.Reassigned, now);
            currentTask?.Cancel(now);
            await SaveInsideTransactionAsync(ct);

            var assignment = await CreateAssignmentAsync(entity, technician, actor.UserId, scheduledAt, note, ct);
            await AddEventAsync(entity, assignment.Id, MaintenanceEventAction.Reassigned, from,
                WithNote($"Chuyển từ {previous?.FullName} sang {technician.FullName}", reason), actor.UserId, ct);
            await NotifyAsync(previous?.UserId, "Công việc đã được chuyển giao",
                $"{entity.RequestNo} - {entity.Title} đã được giao cho kỹ thuật viên khác.", entity.Id, ct);
            await NotifyAsync(technician.UserId, "Bạn được giao việc",
                $"{entity.RequestNo} - {entity.Title}, phòng {scope.RoomCode}.", entity.Id, ct);
        }, cancellationToken);

        return await maintenanceService.GetDetailAsync(actor, entity.Id, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-54 Cancel Maintenance Assignment
    public async Task<MaintenanceRequestDetailResponse> CancelAsync(MaintenanceActor actor, Guid assignmentId,
        CancelMaintenanceRequest request, CancellationToken cancellationToken)
    {
        var (assignment, _) = await GetOwnedAssignmentAsync(actor, assignmentId, cancellationToken);
        EnsureStillOpen(assignment, "cancelled");
        var reason = Optional(request.Reason, "reason", 300);

        var entity = await GetRequestAsync(assignment.RequestId, cancellationToken);
        var task = await taskRepository.GetByAssignmentAsync(assignment.Id, cancellationToken);
        var technician = await technicianRepository.GetByIdAsync(assignment.TechnicianId, cancellationToken);

        var now = Now;
        var from = entity.Status;
        assignment.Close(AssignmentStatus.Cancelled, now);
        task?.Cancel(now);
        entity.ChangeStatus(MaintenanceRequestStatus.Pending, now);
        await AddEventAsync(entity, assignment.Id, MaintenanceEventAction.AssignmentCancelled, from, reason, actor.UserId,
            cancellationToken);
        await NotifyAsync(technician?.UserId, "Công việc đã bị hủy phân công",
            WithNote($"{entity.RequestNo} - {entity.Title} không còn được giao cho bạn.", reason), entity.Id, cancellationToken);
        await SaveAsync(cancellationToken);

        return await maintenanceService.GetDetailAsync(actor, entity.Id, cancellationToken);
    }

    // ---------------------------------------------------------------- helpers
    private (DateTime? ScheduledAt, string? Note) ValidateAssignment(Guid? technicianId, DateTime? scheduledAt, string? note)
    {
        if (technicianId is null || technicianId == Guid.Empty)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("technician"), "technicianId");
        }
        if (scheduledAt is { } at && at <= Now)
        {
            throw Invalid("scheduledAt");
        }
        return (scheduledAt, Optional(note, "note", 300));
    }

    /// <summary>BR-33: the technician belongs to the request's owner, is active, available and can sign in to take the task.</summary>
    private async Task<Technician> GetAssignableTechnicianAsync(Guid technicianId, Guid ownerId, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.GetByIdAsync(technicianId, cancellationToken);
        if (technician is null || technician.OwnerId != ownerId)
        {
            throw BusinessException.NotFound("technician");
        }
        if (!technician.IsActive)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_INACTIVE", "The technician is deactivated.", "technicianId");
        }
        if (!technician.CanTakeNewAssignment)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_UNAVAILABLE",
                "The technician is not available for new assignments.", "technicianId");
        }
        if (technician.UserId is null)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_NO_ACCOUNT",
                "The technician has no SmartLiving account and cannot receive or accept tasks.", "technicianId");
        }
        return technician;
    }

    /// <summary>New active assignment with its task waiting for the technician to accept; the request becomes Assigned.</summary>
    private async Task<MaintenanceAssignment> CreateAssignmentAsync(MaintenanceRequest request, Technician technician,
        Guid assignedBy, DateTime? scheduledAt, string? note, CancellationToken cancellationToken)
    {
        var now = Now;
        var assignment = new MaintenanceAssignment(Guid.NewGuid(), request.Id, technician.Id, assignedBy, scheduledAt, note, now);
        await assignmentRepository.AddAsync(assignment, cancellationToken);
        await taskRepository.AddAsync(new MaintenanceTask(Guid.NewGuid(), assignment.Id, now), cancellationToken);
        request.ChangeStatus(MaintenanceRequestStatus.Assigned, now);
        return assignment;
    }

    private async Task<(MaintenanceAssignment Assignment, MaintenanceRequestScope Scope)> GetOwnedAssignmentAsync(
        MaintenanceActor actor, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await assignmentRepository.GetByIdAsync(assignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        var scope = await GetScopeAsync(assignment.RequestId, cancellationToken);
        return IsOwnerOf(scope, actor) ? (assignment, scope) : throw BusinessException.NotFound("assignment");
    }

    private static void EnsureStillOpen(MaintenanceAssignment assignment, string action)
    {
        if (assignment.Status == AssignmentStatus.Completed)
        {
            throw new BusinessException(ErrorKind.Conflict, "ASSIGNMENT_COMPLETED", $"Completed work cannot be {action}.");
        }
        if (!assignment.IsActive)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                $"Only an active assignment can be {action}; this one is {assignment.Status}.");
        }
    }

    private static string WithNote(string text, string? note) => note is null ? text : $"{text}. {note}";
}
