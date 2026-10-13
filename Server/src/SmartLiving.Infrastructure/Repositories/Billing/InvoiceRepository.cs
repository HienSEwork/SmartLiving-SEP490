using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class InvoiceRepository(SmartLivingDbContext context)
    : GenericRepository<Invoice>(context), IInvoiceRepository
{
}
