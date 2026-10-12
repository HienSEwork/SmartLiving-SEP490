using SmartLiving.BLL.DTOs.Maintenance;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-11 Maintenance Assignment Management (UC-50, UC-52 … UC-54, owner: PhucNV).</summary>
public interface IMaintenanceAssignmentService
{
    /// <summary>UC-50. Unassigned (Pending) requests of the owner's Mini-Houses, sorted by priority or creation time (BR-32, BR-05).</summary>
    Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> GetBoardAsync(MaintenanceActor actor, MaintenanceBoardQuery query,
        CancellationToken cancellationToken);

    /// <summary>UC-52. Assigns an active, available technician of the owner's roster to a Pending request (BR-32, BR-33).</summary>
    /// <exception cref="Exceptions.BusinessException">INVALID_STATUS, TECHNICIAN_INACTIVE, TECHNICIAN_UNAVAILABLE, TECHNICIAN_NO_ACCOUNT, NOT_FOUND.</exception>
    Task<MaintenanceRequestDetailResponse> AssignAsync(MaintenanceActor actor, Guid requestId, AssignTechnicianRequest request,
        CancellationToken cancellationToken);

    /// <summary>UC-53. Closes the active assignment as Reassigned and creates a new one; blocked once the work is completed.</summary>
    Task<MaintenanceRequestDetailResponse> ReassignAsync(MaintenanceActor actor, Guid assignmentId, ReassignTechnicianRequest request,
        CancellationToken cancellationToken);

    /// <summary>UC-54. Cancels the active assignment and returns the request to Pending; blocked once the work is completed.</summary>
    Task<MaintenanceRequestDetailResponse> CancelAsync(MaintenanceActor actor, Guid assignmentId, CancelMaintenanceRequest request,
        CancellationToken cancellationToken);
}
