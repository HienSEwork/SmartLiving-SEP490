using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

public sealed class ListContractsHandler(IContractRepository contractRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<ContractResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await contractRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<ContractResponse>>(entities);
    }
}
