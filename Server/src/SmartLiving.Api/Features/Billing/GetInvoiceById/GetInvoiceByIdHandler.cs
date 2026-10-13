using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class GetInvoiceByIdHandler(IInvoiceRepository invoiceRepository, IMapper mapper)
{
    public async Task<InvoiceResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await invoiceRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("invoice");
        return mapper.Map<InvoiceResponse>(entity);
    }
}
