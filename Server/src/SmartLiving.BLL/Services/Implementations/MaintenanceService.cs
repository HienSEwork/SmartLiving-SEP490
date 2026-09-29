using AutoMapper;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class MaintenanceService(IMaintenanceRequestRepository maintenanceRequestRepository, IMapper mapper) : IMaintenanceService
{
    public async Task<IReadOnlyList<MaintenanceRequestResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await maintenanceRequestRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<MaintenanceRequestResponse>>(entities);
    }

    public async Task<MaintenanceRequestResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await maintenanceRequestRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("maintenance request");
        return mapper.Map<MaintenanceRequestResponse>(entity);
    }
}
