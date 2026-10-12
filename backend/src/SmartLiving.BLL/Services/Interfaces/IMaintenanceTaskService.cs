using SmartLiving.BLL.DTOs.Maintenance;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-12 Maintenance Task Management (UC-55 … UC-59, owner: PhucNV). The actor is always a technician.</summary>
public interface IMaintenanceTaskService
{
    /// <summary>UC-55. Open tasks plus tasks finished in the last 30 days, filtered by progress and priority (BR-34, BR-05).</summary>
    Task<IReadOnlyList<MaintenanceTaskSummaryResponse>> ListMineAsync(MaintenanceActor actor, MaintenanceTaskQuery query,
        CancellationToken cancellationToken);

    /// <summary>UC-56. 403 TASK_NOT_ASSIGNED_TO_YOU for another technician's task.</summary>
    Task<MaintenanceTaskDetailResponse> GetAsync(MaintenanceActor actor, Guid taskId, CancellationToken cancellationToken);

    /// <summary>UC-57. Task and request move to Accepted; the owner and resident are notified.</summary>
    Task<MaintenanceTaskDetailResponse> AcceptAsync(MaintenanceActor actor, Guid taskId, CancellationToken cancellationToken);

    /// <summary>UC-58. Appends a note (and photos) to the timeline; an Accepted task and request become In Progress.</summary>
    Task<MaintenanceTaskDetailResponse> RecordProgressAsync(MaintenanceActor actor, Guid taskId, TaskProgressRequest request,
        IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken);

    /// <summary>UC-59. Result note required; a failed outcome also needs a reason (BR-35). Task and request become Completed.</summary>
    Task<MaintenanceTaskDetailResponse> CompleteAsync(MaintenanceActor actor, Guid taskId, CompleteTaskRequest request,
        IReadOnlyList<UploadedFile> images, CancellationToken cancellationToken);
}
