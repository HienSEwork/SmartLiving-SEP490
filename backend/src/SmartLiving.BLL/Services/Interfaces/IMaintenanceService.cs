using SmartLiving.BLL.DTOs.Maintenance;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-10 business logic (owner: AnNCH).</summary>
public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceRequestResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the maintenance request does not exist.</exception>
    Task<MaintenanceRequestResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
