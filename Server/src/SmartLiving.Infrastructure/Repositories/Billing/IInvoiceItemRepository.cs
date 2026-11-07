using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-09 data access for <see cref="InvoiceItem"/>.</summary>
public interface IInvoiceItemRepository : IGenericRepository<InvoiceItem>
{
    /// <summary>The lines of a bill (tracked), to release their readings when the bill is cancelled.</summary>
    Task<List<InvoiceItem>> ListTrackedAsync(Guid invoiceId, CancellationToken cancellationToken);
}
