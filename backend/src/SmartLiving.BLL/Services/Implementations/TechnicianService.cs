using AutoMapper;
using SmartLiving.BLL.DTOs.Technicians;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class TechnicianService(ITechnicianRepository technicianRepository, IMapper mapper) : ITechnicianService
{
    public async Task<IReadOnlyList<TechnicianResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await technicianRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<TechnicianResponse>>(entities);
    }

    public async Task<TechnicianResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await technicianRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("technician");
        return mapper.Map<TechnicianResponse>(entity);
    }
}
