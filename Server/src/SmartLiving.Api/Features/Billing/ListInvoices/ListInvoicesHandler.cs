using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class ListInvoicesHandler(IInvoiceRepository invoiceRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<InvoiceResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await invoiceRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<InvoiceResponse>>(entities);
    }
}
