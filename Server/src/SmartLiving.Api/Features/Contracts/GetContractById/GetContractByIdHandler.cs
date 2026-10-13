using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

public sealed class GetContractByIdHandler(IContractRepository contractRepository, IMapper mapper)
{
    public async Task<ContractResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await contractRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("contract");
        return mapper.Map<ContractResponse>(entity);
    }
}
