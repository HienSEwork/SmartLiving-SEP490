using AutoMapper;
using SmartLiving.BLL.DTOs.Billing;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class BillingService(IInvoiceRepository invoiceRepository, IMapper mapper) : IBillingService
{
    public async Task<IReadOnlyList<InvoiceResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await invoiceRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<InvoiceResponse>>(entities);
    }

    public async Task<InvoiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await invoiceRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("invoice");
        return mapper.Map<InvoiceResponse>(entity);
    }
}
