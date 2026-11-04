using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class InvoiceItemRepository(SmartLivingDbContext context)
    : GenericRepository<InvoiceItem>(context), IInvoiceItemRepository
{
    public Task<List<InvoiceItem>> ListTrackedAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        Set.Where(i => i.InvoiceId == invoiceId).ToListAsync(cancellationToken);
}
