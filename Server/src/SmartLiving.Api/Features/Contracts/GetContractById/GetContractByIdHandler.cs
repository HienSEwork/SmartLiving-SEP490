using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-103 one contract inside the owner's scope.</summary>
public sealed class GetContractByIdHandler(ContractService contracts)
{
    public async Task<ContractResponse> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var managed = await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        return ContractService.ToResponse(managed) with
        {
            HolderLeft = managed.Contract.Status == ContractStatus.Active && (await contracts.HolderLeftAsync([id], cancellationToken)).Contains(id),
        };
    }
}
