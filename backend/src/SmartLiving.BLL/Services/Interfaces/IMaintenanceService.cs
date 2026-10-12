using SmartLiving.BLL.DTOs.Maintenance;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-10 Maintenance Request Management (UC-45 … UC-49, owner: PhucNV).</summary>
public interface IMaintenanceService
{
    /// <summary>UC-45. A resident reports an issue for a room they currently occupy (BR-08); the request starts Pending.</summary>
    /// <exception cref="Exceptions.BusinessException">MSG02/MSG03 invalid input, ROOM_NOT_OCCUPIED (403), NOT_FOUND diagnosis, MSG04 diagnosis already used.</exception>
    Task<MaintenanceRequestDetailResponse> CreateAsync(MaintenanceActor actor, CreateMaintenanceRequest request,
        IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken);

    /// <summary>UC-46. Residents see their own requests; owners see requests of the Mini-Houses they manage; admins see all.</summary>
    Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> ListAsync(MaintenanceActor actor, MaintenanceRequestQuery query,
        CancellationToken cancellationToken);

    /// <summary>UC-47 / UC-61. NOT_FOUND when the request does not exist or is outside the actor's scope (BR-05).</summary>
    Task<MaintenanceRequestDetailResponse> GetDetailAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>UC-48. Only while Pending and unassigned (BR-31); otherwise 409 REQUEST_LOCKED.</summary>
    Task<MaintenanceRequestDetailResponse> UpdateAsync(MaintenanceActor actor, Guid id, UpdateMaintenanceRequest request,
        CancellationToken cancellationToken);

    /// <summary>UC-49. Only while Pending (BR-31); otherwise 409 INVALID_STATUS.</summary>
    Task<MaintenanceRequestDetailResponse> CancelAsync(MaintenanceActor actor, Guid id, CancelMaintenanceRequest request,
        CancellationToken cancellationToken);
}
