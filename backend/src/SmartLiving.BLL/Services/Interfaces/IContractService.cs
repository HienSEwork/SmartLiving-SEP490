using SmartLiving.BLL.DTOs.Contracts;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-22 business logic (owner: HienNN).</summary>
public interface IContractService
{
    Task<IReadOnlyList<ContractResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the contract does not exist.</exception>
    Task<ContractResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
