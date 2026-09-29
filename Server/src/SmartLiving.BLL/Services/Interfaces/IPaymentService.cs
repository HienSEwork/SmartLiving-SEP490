using SmartLiving.BLL.DTOs.Payments;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-23 business logic (owner: PhucNV).</summary>
public interface IPaymentService
{
    Task<IReadOnlyList<PaymentResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the payment does not exist.</exception>
    Task<PaymentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
