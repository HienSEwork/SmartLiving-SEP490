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
}

public sealed record MaintenanceAssignmentRow(
    Guid Id, Guid RequestId, Guid TechnicianId, string TechnicianName, string TechnicianPhone, string Specialty,
    Guid? TechnicianUserId, Guid AssignedBy, DateTime AssignedAt, DateTime? ScheduledAt, string? Note, string Status,
    DateTime UpdatedAt, Guid? TaskId, string? TaskProgress, string? TaskNote, string? Result, string? FailureReason,
    decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt, DateTime? CompletedAt, bool QuoteRequired,
    decimal? CostLimit);
