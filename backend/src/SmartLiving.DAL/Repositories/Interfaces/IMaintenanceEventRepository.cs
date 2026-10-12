using SmartLiving.DAL.Models;

namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>FE-12 / FE-13 data access for the <see cref="MaintenanceEvent"/> timeline.</summary>
public interface IMaintenanceEventRepository : IGenericRepository<MaintenanceEvent>
{
    /// <summary>Timeline of the request with the actor's name and role, oldest first (not tracked).</summary>
    Task<IReadOnlyList<MaintenanceEventRow>> ListForRequestAsync(Guid requestId, CancellationToken cancellationToken);
}

public sealed record MaintenanceEventRow(
    Guid Id, Guid RequestId, Guid? AssignmentId, string Action, string? FromStatus, string? ToStatus, string? Note,
    Guid ActorUserId, string ActorName, string ActorRole, DateTime CreatedAt);
