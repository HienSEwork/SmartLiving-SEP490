using AutoMapper;
using SmartLiving.BLL.DTOs.Contracts;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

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
