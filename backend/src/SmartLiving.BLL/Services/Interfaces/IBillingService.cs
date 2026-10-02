using SmartLiving.BLL.DTOs.Billing;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-09 business logic (owner: PhucNV).</summary>
public interface IBillingService
{
    Task<IReadOnlyList<InvoiceResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the invoice does not exist.</exception>
    Task<InvoiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
