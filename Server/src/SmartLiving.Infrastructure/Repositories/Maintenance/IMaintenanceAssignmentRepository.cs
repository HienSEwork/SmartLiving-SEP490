using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-11 data access for <see cref="MaintenanceAssignment"/>.</summary>
public interface IMaintenanceAssignmentRepository : IGenericRepository<MaintenanceAssignment>
{
    /// <summary>Tracked active assignment of the request, or null.</summary>
    Task<MaintenanceAssignment?> GetActiveForRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Every assignment of the request with its technician and task, oldest first (not tracked).</summary>
    Task<IReadOnlyList<MaintenanceAssignmentRow>> ListForRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Number of active (incomplete) assignments per technician; technicians without any are omitted.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountOpenByTechnicianAsync(IReadOnlyCollection<Guid> technicianIds, CancellationToken cancellationToken);

    /// <summary>
    /// Appointment times the technician login has already taken on, across every owner they work for: active assignments
    /// whose task was accepted or is in progress, scheduled strictly between <paramref name="after"/> and
    /// <paramref name="before"/>. <paramref name="exceptAssignmentId"/> leaves one assignment out. Not tracked.
    /// </summary>
    Task<IReadOnlyList<DateTime>> ListTakenAppointmentsAsync(Guid technicianUserId, DateTime after, DateTime before,
        Guid? exceptAssignmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Active assignments of the technician login, with any owner, still waiting to be accepted and scheduled strictly
    /// between <paramref name="after"/> and <paramref name="before"/>, except <paramref name="exceptAssignmentId"/>. Not tracked.
    /// </summary>
    Task<IReadOnlyList<WaitingAppointmentRow>> ListWaitingAppointmentsAsync(Guid technicianUserId, DateTime after, DateTime before,
        Guid exceptAssignmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Requests among <paramref name="requestIds"/> whose active assignment still waits to be accepted although its
    /// technician login has accepted other work closer than <paramref name="appointmentLength"/> to that time.
    /// </summary>
    Task<IReadOnlySet<Guid>> FindScheduleClashesAsync(IReadOnlyCollection<Guid> requestIds, TimeSpan appointmentLength,
        CancellationToken cancellationToken);
}

/// <summary>A booked appointment the technician has not accepted yet, with the name the owner gave the technician.</summary>
public sealed record WaitingAppointmentRow(Guid AssignmentId, Guid RequestId, string TechnicianName);

public sealed record MaintenanceAssignmentRow(
    Guid Id, Guid RequestId, Guid TechnicianId, string TechnicianName, string TechnicianPhone, string Specialty,
    Guid? TechnicianUserId, Guid AssignedBy, DateTime AssignedAt, DateTime? ScheduledAt, string? Note, string Status,
    DateTime UpdatedAt, Guid? TaskId, string? TaskProgress, string? TaskNote, string? Result, string? FailureReason,
    decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt, DateTime? CompletedAt, bool QuoteRequired,
    decimal? CostLimit);
