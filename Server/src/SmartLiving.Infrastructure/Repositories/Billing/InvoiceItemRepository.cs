using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class InvoiceItemRepository(SmartLivingDbContext context)
    : GenericRepository<InvoiceItem>(context), IInvoiceItemRepository
{
}
