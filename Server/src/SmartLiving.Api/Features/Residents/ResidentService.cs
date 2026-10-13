using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

public sealed class ResidentService(IResidentRepository residentRepository, IMapper mapper) : IResidentService
{
    public async Task<IReadOnlyList<ResidentResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await residentRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<ResidentResponse>>(entities);
    }

    public async Task<ResidentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await residentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("resident");
        return mapper.Map<ResidentResponse>(entity);
    }
}
