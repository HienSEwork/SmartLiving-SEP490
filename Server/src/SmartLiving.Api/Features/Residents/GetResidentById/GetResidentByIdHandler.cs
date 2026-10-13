using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

public sealed class GetResidentByIdHandler(IResidentRepository residentRepository, IMapper mapper)
{
    public async Task<ResidentResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await residentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("resident");
        return mapper.Map<ResidentResponse>(entity);
    }
}
