using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Assignment rules shared by Assign, Reassign and Cancel Assignment (FE-11).</summary>
public sealed class AssignmentSupportService(
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceTaskRepository taskRepository,
    ITechnicianRepository technicianRepository,
    MaintenanceWorkflowService workflow)
{
    /// <summary>The appointment in a notice: an inspection when a quote has to come first. Empty without a time.</summary>
    public static string AppointmentText(bool quoteRequired, DateTime? scheduledAt) => scheduledAt is { } at
        ? $" Lịch hẹn {(quoteRequired ? "kiểm tra" : "sửa chữa")} lúc {TechnicianScheduleService.Local(at)}."
        : string.Empty;

    public (DateTime? ScheduledAt, string? Note, decimal? CostLimit) ValidateAssignment(Guid? technicianId, DateTime? scheduledAt,
        string? note, decimal? costLimit)
    {
        if (technicianId is null || technicianId == Guid.Empty)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", MaintenanceRules.Msg02("technician"), "technicianId");
        }
        if (scheduledAt is { } at && at <= workflow.Now)
        {
            throw MaintenanceRules.Invalid("scheduledAt");
        }
        if (costLimit is < 0 or > QuoteService.MaxAmount)
        {
            throw MaintenanceRules.Invalid("costLimit");
        }
        return (scheduledAt, MaintenanceRules.Optional(note, "note", 300), costLimit);
    }

    /// <summary>BR-33: the technician belongs to the request's owner, is active, available and can sign in to take the task.</summary>
    public async Task<Technician> GetAssignableTechnicianAsync(Guid technicianId, Guid ownerId, CancellationToken cancellationToken)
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
        if (!await technicianRepository.IsAccountActiveAsync(technician.UserId.Value, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_ACCOUNT_LOCKED",
                "Tài khoản của kỹ thuật viên đang bị khoá, không thể giao việc.", "technicianId");
        }
        return technician;
    }

    /// <summary>New active assignment with its task waiting for the technician to accept; the request becomes Assigned.</summary>
    public async Task<MaintenanceAssignment> CreateAssignmentAsync(MaintenanceRequest request, Technician technician,
        Guid assignedBy, DateTime? scheduledAt, string? note, bool quoteRequired, decimal? costLimit, CancellationToken cancellationToken)
    {
        var now = workflow.Now;
        var assignment = new MaintenanceAssignment(Guid.NewGuid(), request.Id, technician.Id, assignedBy, scheduledAt, note, now,
            quoteRequired, costLimit);
        await assignmentRepository.AddAsync(assignment, cancellationToken);
        await taskRepository.AddAsync(new MaintenanceTask(Guid.NewGuid(), assignment.Id, now), cancellationToken);
        request.ChangeStatus(MaintenanceRequestStatus.Assigned, now);
        return assignment;
    }

    public async Task<(MaintenanceAssignment Assignment, MaintenanceRequestScope Scope)> GetOwnedAssignmentAsync(
        Actor actor, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await assignmentRepository.GetByIdAsync(assignmentId, cancellationToken)
                         ?? throw BusinessException.NotFound("assignment");
        var scope = await workflow.GetScopeAsync(assignment.RequestId, cancellationToken);
        return MaintenanceRules.IsOwnerOf(scope, actor) ? (assignment, scope) : throw BusinessException.NotFound("assignment");
    }

    public static void EnsureStillOpen(MaintenanceAssignment assignment, string action)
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

    public static string WithNote(string text, string? note) => note is null ? text : $"{text}. {note}";
}
