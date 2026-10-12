using SmartLiving.BLL.DTOs.Maintenance;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-13 Maintenance History Management (UC-60 … UC-64, owner: PhucNV).</summary>
public interface IMaintenanceHistoryService
{
    /// <summary>UC-60. Open and closed records of the owner's Mini-Houses, filterable by Mini-House, room, technician, status and creation date.</summary>
    Task<IReadOnlyList<MaintenanceHistoryItemResponse>> ListAsync(MaintenanceActor actor, MaintenanceHistoryQuery query,
        CancellationToken cancellationToken);

    /// <summary>UC-61. Full timeline (creation, assignment, progress, completion or cancellation) with actor and timestamp.</summary>
    Task<MaintenanceRequestDetailResponse> GetRecordAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>UC-62. Records of one room, optionally of one equipment category, with issue description and outcome.</summary>
    Task<IReadOnlyList<MaintenanceHistoryItemResponse>> ListForRoomAsync(MaintenanceActor actor, Guid roomId, string? category,
        CancellationToken cancellationToken);

    /// <summary>UC-63. Residents see only their own requests; technicians only the requests they were assigned to.</summary>
    Task<IReadOnlyList<MaintenanceHistoryItemResponse>> ListMineAsync(MaintenanceActor actor, CancellationToken cancellationToken);

    /// <summary>UC-64. One cost assessment per completed request (BR-37); recording it closes the record.</summary>
    /// <exception cref="Exceptions.BusinessException">MSG02/MSG03 invalid input, INVALID_STATUS when not Completed, MSG04 when already assessed.</exception>
    Task<MaintenanceRequestDetailResponse> RecordAssessmentAsync(MaintenanceActor actor, Guid id, RecordAssessmentRequest request,
        CancellationToken cancellationToken);
}
