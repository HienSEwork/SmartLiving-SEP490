using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.DTOs.Technicians;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-14 Technician Management (UC-51, UC-65 … UC-69, owner: PhucNV).</summary>
public interface ITechnicianService
{
    /// <summary>UC-51. Active, available technicians of the owner, least busy first (BR-33).</summary>
    Task<IReadOnlyList<TechnicianResponse>> ListAvailableAsync(MaintenanceActor actor, string? specialty, CancellationToken cancellationToken);

    /// <summary>UC-65. Adds a technician to the owner's roster; a linked account must already have the Technician role (BR-16).</summary>
    /// <exception cref="Exceptions.BusinessException">MSG02/MSG03 invalid input, MSG04 duplicate phone or account, TECHNICIAN_ROLE_REQUIRED.</exception>
    Task<TechnicianDetailResponse> CreateAsync(MaintenanceActor actor, CreateTechnicianRequest request, CancellationToken cancellationToken);

    /// <summary>UC-66. Search by name or phone, filter by specialty, status and availability (BR-05: own roster only).</summary>
    Task<IReadOnlyList<TechnicianResponse>> ListAsync(MaintenanceActor actor, TechnicianQuery query, CancellationToken cancellationToken);

    /// <summary>UC-66. Technician details with the assignments still open.</summary>
    Task<TechnicianDetailResponse> GetAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>UC-67. Updates name, phone and specialty; assignments keep referring to the same technician.</summary>
    Task<TechnicianDetailResponse> UpdateAsync(MaintenanceActor actor, Guid id, UpdateTechnicianRequest request, CancellationToken cancellationToken);

    /// <summary>UC-68. Profile of the signed-in technician (current availability before changing it).</summary>
    Task<TechnicianResponse> GetMyProfileAsync(MaintenanceActor actor, CancellationToken cancellationToken);

    /// <summary>UC-68. The signed-in technician changes their availability; existing tasks are unchanged.</summary>
    Task<TechnicianResponse> UpdateMyAvailabilityAsync(MaintenanceActor actor, UpdateAvailabilityRequest request, CancellationToken cancellationToken);

    /// <summary>UC-69. Deactivation is blocked by open assignments; reactivation needs the reviewed contact and specialty.</summary>
    Task<TechnicianDetailResponse> ChangeStatusAsync(MaintenanceActor actor, Guid id, ChangeTechnicianStatusRequest request,
        CancellationToken cancellationToken);
}
