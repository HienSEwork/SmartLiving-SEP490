using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-12 data access for <see cref="MaintenanceTask"/>.</summary>
public interface IMaintenanceTaskRepository : IGenericRepository<MaintenanceTask>
{
    /// <summary>Tracked task of the assignment, or null.</summary>
    Task<MaintenanceTask?> GetByAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Tasks of the technician's roster entries whose assignment is still active, plus finished ones completed at or after
    /// <paramref name="finishedSince"/> (pass <see cref="DateTime.MaxValue"/> for open tasks only). Not tracked.
    /// </summary>
    Task<IReadOnlyList<MaintenanceTaskRow>> ListForTechnicianAsync(IReadOnlyCollection<Guid> technicianIds, DateTime finishedSince,
        CancellationToken cancellationToken);

    /// <summary>Task with its assignment, request and location, or null (not tracked).</summary>
    Task<MaintenanceTaskRow?> GetRowAsync(Guid taskId, CancellationToken cancellationToken);
}

public sealed record MaintenanceTaskRow(
    Guid Id, Guid AssignmentId, Guid TechnicianId, string AssignmentStatus, Guid RequestId, string RequestNo,
    string Category, string Title, string Description, string Priority, string RequestStatus, DateTime? PreferredTime,
    string Progress, Guid RoomId, string RoomCode, int? Floor, Guid MiniHouseId, string MiniHouseName, string Address,
    decimal? Latitude, decimal? Longitude, string ResidentName, string? ResidentPhone, DateTime AssignedAt,
    DateTime? ScheduledAt, string? AssignmentNote, string? Note, string? Result, string? FailureReason,
    decimal? MaterialCost, decimal? LaborCost, DateTime? StartedAt, DateTime? CompletedAt, DateTime UpdatedAt,
    bool QuoteRequired, decimal? CostLimit, int? DurationMinutes, string OwnerName, string? OwnerPhone);
