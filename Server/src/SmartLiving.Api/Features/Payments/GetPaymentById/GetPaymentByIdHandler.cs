using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Payments;

public sealed class GetPaymentByIdHandler(PaymentAccessService access)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the payment does not exist or is outside the caller's scope (BR-05).</exception>
    public async Task<PaymentResponse> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken) =>
        PaymentMapping.ToResponse(await access.GetPaymentRowAsync(PaymentAccessService.ScopeOf(actor), id, cancellationToken));
}
