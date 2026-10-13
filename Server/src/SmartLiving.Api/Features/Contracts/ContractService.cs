using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

public sealed class ContractService(IContractRepository contractRepository, IMapper mapper) : IContractService
{
    public async Task<IReadOnlyList<ContractResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await contractRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<ContractResponse>>(entities);
    }

    public async Task<ContractResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await contractRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("contract");
        return mapper.Map<ContractResponse>(entity);
    }
}
