namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 business logic (owner: PhucNV).</summary>
public interface IPaymentService
{
    Task<IReadOnlyList<PaymentResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the payment does not exist.</exception>
    Task<PaymentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
