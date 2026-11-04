using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class GetInvoiceByIdHandler(IInvoiceRepository invoices, BillingService billing)
{
    /// <exception cref="BusinessException">NOT_FOUND when the bill does not exist or is outside the caller's scope (BR-05).</exception>
    public async Task<InvoiceResponse> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var row = await invoices.GetRowAsync(BillingService.ScopeOf(actor), id, cancellationToken) ?? throw BusinessException.NotFound("invoice");
        return (await billing.ResponsesAsync([row], cancellationToken))[0];
    }
}
